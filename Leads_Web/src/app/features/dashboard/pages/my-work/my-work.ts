import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type { CrmMyWorkDto } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { KpiCard } from '@features/dashboard/components/kpi-card/kpi-card';
import { WorkQueueList } from '@features/dashboard/components/work-queue-list/work-queue-list';
import type {
  DashboardFilters,
  KpiItem,
  WorkQueueItemDto,
  WorkQueueItemType,
  WorkQueueResponse,
  WorkQueueSeverity,
} from '@features/dashboard/models/dashboard.models';
import {
  WORK_QUEUE_SEVERITY_OPTIONS,
  WORK_QUEUE_TYPE_LABELS,
} from '@features/dashboard/models/dashboard.models';
import { DashboardService } from '@features/dashboard/services/dashboard.service';
import { UserPreferencesService } from '@core/preferences/user-preferences.service';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { DateTimeValue } from '@shared/ui/value/date-time-value';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { SelectField } from '@shared/ui/forms/select-field/select-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { DateField } from '@shared/ui/forms/date-field/date-field';

type MyWorkFilterForm = FormGroup<{
  from: FormControl<string>;
  to: FormControl<string>;
  ownerId: FormControl<string>;

  /** Filtros leves da fila. O painel analítico é outra tela, e continua sendo. */
  queueType: FormControl<string>;
  queueSeverity: FormControl<string>;
}>;

@Component({
  selector: 'app-my-work-page',
  imports: [DateField, DateTimeValue, EmptyState, ErrorState, FilterBar, KpiCard, LoadingState, OwnerSelect, PageHeader, ReactiveFormsModule, RouterLink, SelectField, WorkQueueList],
  templateUrl: './my-work.html',
  styleUrl: './my-work.scss',
})
export class MyWorkPage {
  private readonly dashboard = inject(DashboardService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);
  private readonly preferences = inject(UserPreferencesService);

  protected readonly filtersForm: MyWorkFilterForm = new FormGroup({
    from: new FormControl('', { nonNullable: true }),
    to: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
    queueType: new FormControl('', { nonNullable: true }),
    queueSeverity: new FormControl('', { nonNullable: true }),
  });

  protected readonly data = signal<CrmMyWorkDto | null>(null);
  protected readonly queue = signal<WorkQueueResponse | null>(null);
  protected readonly loading = signal(true);
  protected readonly queueLoading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly queueError = signal('');

  protected readonly severityOptions = WORK_QUEUE_SEVERITY_OPTIONS;

  protected readonly queueItems = computed<readonly WorkQueueItemDto[]>(
    () => this.queue()?.items ?? [],
  );

  protected readonly queueTotal = computed(() => this.queue()?.total ?? 0);

  /**
   * Quantos itens existem de cada tipo, como o servidor contou.
   *
   * Independente do filtro de tipo: quem está olhando só os follow-ups atrasados continua
   * vendo que existem quatro propostas vencendo ao lado.
   */
  protected readonly queueTypeCounts = computed(() =>
    (this.queue()?.countsByType ?? [])
      .filter((entry) => (entry.count ?? 0) > 0)
      .map((entry) => ({
        value: entry.type as WorkQueueItemType,
        label: entry.type ? WORK_QUEUE_TYPE_LABELS[entry.type].label : 'Pendência',
        count: entry.count ?? 0,
      })),
  );

  /** A fila não viu tudo: alguma fonte atingiu o teto do servidor. */
  protected readonly queueTruncated = computed(() => this.queue()?.isTruncated === true);

  protected readonly primaryKpis = computed<readonly KpiItem[]>(() => {
    const work = this.data();
    const leads = work?.assignedLeads;
    const opportunities = work?.assignedOpportunities;
    const activities = work?.myActivities;

    return [
      this.kpi(
        'Oportunidades abertas',
        opportunities?.open,
        'Pipeline sob responsabilidade',
        '/app/opportunities',
        {
          ownerId: work?.ownerId,
          status: 'Open',
        },
      ),
      this.kpi(
        'Valor em aberto',
        this.money(opportunities?.openValue),
        'Valor esperado no pipeline',
        '/app/opportunities',
        { ownerId: work?.ownerId, status: 'Open' },
        'success',
      ),
      this.kpi('Leads atribuídos', leads?.total, 'Base sob responsabilidade', '/app/leads', {
        ownerId: work?.ownerId,
      }),
      this.kpi('Atividades hoje', activities?.today, 'Agenda do dia', '/app/activities', {
        filter: 'today',
      }),
    ];
  });

  protected readonly followUpKpis = computed<readonly KpiItem[]>(() => {
    const work = this.data();
    const leads = work?.assignedLeads;
    const activities = work?.myActivities;
    const estimates = work?.myEstimates;
    const proposals = work?.myProposals;

    return [
      this.kpi(
        'Leads pendentes',
        leads?.pendingActive,
        'Ainda precisam de andamento',
        '/app/leads',
        {
          ownerId: work?.ownerId,
          status: 'Created',
        },
        'warning',
      ),
      this.kpi(
        'Atividades atrasadas',
        activities?.overdue,
        'Follow-ups vencidos',
        '/app/activities',
        {
          filter: 'overdue',
        },
        'danger',
      ),
      this.kpi(
        'Próximas atividades',
        activities?.upcoming,
        'Compromissos futuros',
        '/app/activities',
        {
          filter: 'upcoming',
        },
      ),
      this.kpi(
        'Estimativas em rascunho',
        estimates?.drafts,
        'Estimativas em preparação',
        '/app/estimates',
        {
          status: 'Draft',
        },
      ),
      this.kpi(
        'Propostas em rascunho',
        proposals?.drafts,
        'Propostas em preparação',
        '/app/proposals',
        {
          status: 'Draft',
        },
      ),
      this.kpi(
        'Propostas enviadas',
        proposals?.sentAwaitingReturn,
        'Aguardando retorno',
        '/app/proposals',
        {
          status: 'Sent',
        },
        'info',
      ),
    ];
  });

  protected readonly kpis = computed<readonly KpiItem[]>(() => [
    ...this.primaryKpis(),
    ...this.followUpKpis(),
  ]);

  protected readonly hasData = computed(() =>
    this.kpis().some((item) => Number(String(item.value).replace(/\D/g, '')) > 0),
  );

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const filters = {
        from: params.get('from') ?? '',
        to: params.get('to') ?? '',
        ownerId: params.get('ownerId') ?? '',
        queueType: params.get('queueType') ?? '',
        queueSeverity: params.get('queueSeverity') ?? '',
      };
      this.filtersForm.setValue(filters, { emitEvent: false });
      this.load(filters);
      this.loadQueue(filters);
    });
  }

  protected applyFilters(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: this.toQueryParams(this.filtersForm.getRawValue()),
    });
  }

  protected clearFilters(): void {
    this.filtersForm.reset({ from: '', to: '', ownerId: '', queueType: '', queueSeverity: '' });
    void this.router.navigate([], { relativeTo: this.route, queryParams: {} });
  }

  /** Um clique no contador de um tipo filtra a fila por ele; clicar de novo volta ao todo. */
  protected toggleQueueType(type: WorkQueueItemType): void {
    const current = this.filtersForm.controls.queueType.value;
    this.filtersForm.patchValue({ queueType: current === type ? '' : type });
    this.applyFilters();
  }

  protected isQueueTypeActive(type: WorkQueueItemType): boolean {
    return this.filtersForm.controls.queueType.value === type;
  }

  private loadQueue(filters: { ownerId: string; queueType: string; queueSeverity: string }): void {
    this.queueLoading.set(true);
    this.queueError.set('');

    this.dashboard
      .getWorkQueue({
        pageSize: 25,
        type: (filters.queueType || null) as WorkQueueItemType | null,
        minSeverity: (filters.queueSeverity || null) as WorkQueueSeverity | null,

        // Ver a fila de outra pessoa é trabalho de gestão, e o servidor recusa quem não
        // gerencia. Mandar o parâmetro sem a capability só produziria um 403.
        ownerId: this.auth.can('users.read') ? filters.ownerId || null : null,
        timeZone: this.preferences.preferences().timeZone,
      })
      .pipe(
        catchError(() => {
          this.queue.set(null);
          this.queueError.set('Não foi possível carregar sua fila de trabalho agora.');
          return of(null);
        }),
        finalize(() => this.queueLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => {
        if (response) this.queue.set(response);
      });
  }

  private load(filters: DashboardFilters): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.dashboard
      .getMyWork(this.auth.can('users.read') ? filters : { ...filters, ownerId: null })
      .pipe(
        catchError(() => {
          this.data.set(null);
          this.errorMessage.set('Não foi possível carregar sua operação agora.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((work) => {
        if (work) {
          this.data.set(work);
        }
      });
  }

  private kpi(
    label: string,
    value: number | string | null | undefined,
    description: string,
    route: string,
    queryParams: Params = {},
    tone: KpiItem['tone'] = 'default',
  ): KpiItem {
    return {
      label,
      value: value ?? 0,
      description,
      route,
      queryParams,
      tone,
    };
  }

  private money(value: number | null | undefined): string {
    return new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(
      value ?? 0,
    );
  }

  private toQueryParams(filters: DashboardFilters): Params {
    return {
      from: filters.from || null,
      to: filters.to || null,
      ownerId: this.auth.can('users.read') ? filters.ownerId || null : null,
      queueType: this.filtersForm.controls.queueType.value || null,
      queueSeverity: this.filtersForm.controls.queueSeverity.value || null,
    };
  }
}
