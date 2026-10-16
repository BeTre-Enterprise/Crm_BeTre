import { Component, DestroyRef, inject, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { CompanySelect } from '@features/companies/components/company-select/company-select';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell, type DataTableSort } from '@shared/ui/data-table-shell/data-table-shell';
import { EntityAvatar } from '@shared/ui/entity-avatar/entity-avatar';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { MoneyValue } from '@shared/ui/value/money-value';

import { OpportunityStageSelect } from '../../components/opportunity-stage-select/opportunity-stage-select';
import {
  OPPORTUNITY_SORT_COLUMNS,
  type OpportunityDto,
  type OpportunityFilters,
  type OpportunityPage,
  type OpportunitySortColumn,
  type OpportunityStatus,
} from '../../models/opportunities.models';
import { OpportunitiesService } from '../../services/opportunities.service';
import { OpportunityStatusBadge } from '../../components/opportunity-status-badge/opportunity-status-badge';
import { pageFromUrl, pageSizeFromUrl, sortFromUrl } from '@core/navigation/list-url-state';
import { LatestRequest } from '@shared/utils/latest-request';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { SortableHeader } from '@shared/ui/data-table-shell/sortable-header/sortable-header';
import { FilterChips } from '@shared/ui/filter-chips/filter-chips';
import type { FilterChipItem } from '@shared/ui/filter-chips/filter-chips';
import { Meter } from '@shared/ui/meter/meter';
import { DateField } from '@shared/ui/forms/date-field/date-field';

type OpportunitiesFilterForm = FormGroup<{
  query: FormControl<string>;
  status: FormControl<string>;
  stageId: FormControl<string>;
  companyId: FormControl<string>;
  ownerId: FormControl<string>;
  from: FormControl<string>;
  to: FormControl<string>;
}>;

@Component({
  selector: 'app-opportunities-list-page',
  imports: [ActionButton, CanDirective, CompanySelect, DataTableShell, DateField, EntityAvatar, FilterBar, FilterChips, Meter, MoneyValue, OpportunityStageSelect, OpportunityStatusBadge, OwnerAvatar, PageHeader, ReactiveFormsModule, RouterLink, SelectField, SortableHeader, TextField],
  templateUrl: './opportunities-list.html',
  styleUrl: './opportunities-list.scss',
})
export class OpportunitiesListPage {
  private readonly opportunities = inject(OpportunitiesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly users = inject(UsersLookupService);
  protected readonly auth = inject(AuthService);

  protected readonly filtersForm: OpportunitiesFilterForm = new FormGroup({
    query: new FormControl('', { nonNullable: true }),
    status: new FormControl('', { nonNullable: true }),
    stageId: new FormControl('', { nonNullable: true }),
    companyId: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
    from: new FormControl('', { nonNullable: true }),
    to: new FormControl('', { nonNullable: true }),
  });

  protected readonly page = signal<OpportunityPage | null>(null);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);

  /** Vocabulario do filtro de responsavel, traduzido uma vez para o SelectField. */
  protected readonly ownerSelectOptions = computed<readonly SelectOption[]>(() =>
    this.ownerOptions().map((owner) => ({ value: owner.id, label: owner.label })),
  );
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected currentPage = 1;
  protected pageSize = 20;
  protected sortBy: OpportunitySortColumn = 'updatedAt';
  protected sortDir: DataTableSort['sortDir'] = 'desc';

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.currentPage = pageFromUrl(params);
      this.pageSize = pageSizeFromUrl(params);
      const sort = sortFromUrl(params, OPPORTUNITY_SORT_COLUMNS, {
        sortBy: 'updatedAt',
        sortDir: 'desc',
      });
      this.sortBy = sort.sortBy;
      this.sortDir = sort.sortDir;
      this.filtersForm.setValue(
        {
          query: params.get('query') ?? '',
          status: params.get('status') ?? '',
          stageId: params.get('stageId') ?? '',
          companyId: params.get('companyId') ?? '',
          ownerId: params.get('ownerId') ?? '',
          from: params.get('from') ?? '',
          to: params.get('to') ?? '',
        },
        { emitEvent: false },
      );
      this.load();
    });
  }

  protected items(): readonly OpportunityDto[] {
    return this.page()?.items ?? [];
  }

  protected ownerLabel(ownerId: string | null | undefined): string {
    if (!ownerId) {
      return 'Sem responsável';
    }

    return (
      this.ownerOptions().find((owner) => owner.id === ownerId)?.label ??
      'Responsável não encontrado'
    );
  }

  protected ownerEmail(ownerId: string | null | undefined): string {
    return this.ownerOption(ownerId)?.email ?? '';
  }

  protected ownerRoles(ownerId: string | null | undefined): readonly string[] {
    return this.ownerOption(ownerId)?.roles ?? [];
  }

  protected titleInitials(title: string | null | undefined): string {
    return this.initials(title || '?');
  }

  protected visibleCount(): number {
    return this.items().length;
  }

  protected openCount(): number {
    return this.items().filter((opp) => opp.status === 'Open').length;
  }

  protected weightedValue(): number {
    return this.items().reduce(
      (total, opp) => total + (opp.expectedValue ?? 0) * this.probabilityRatio(opp.probability),
      0,
    );
  }

  protected totalExpectedValue(): number {
    return this.items().reduce((total, opp) => total + (opp.expectedValue ?? 0), 0);
  }

  protected averageTicket(): number {
    const valued = this.items().filter((opp) => (opp.expectedValue ?? 0) > 0);
    if (valued.length === 0) {
      return 0;
    }

    return this.totalExpectedValue() / valued.length;
  }

  protected probabilityPercent(opp: OpportunityDto): number {
    return Math.round(this.probabilityRatio(opp.probability) * 100);
  }

  private probabilityRatio(value: number | null | undefined): number {
    if (value === null || value === undefined || Number.isNaN(Number(value))) return 0;
    const raw = Number(value);
    const ratio = raw > 1 ? raw / 100 : raw;
    return Math.min(1, Math.max(0, ratio));
  }

  protected closeDateLabel(value: string | null | undefined): string {
    if (!value) {
      return '-';
    }

    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return '-';
    }

    return date.toLocaleDateString('pt-BR', {
      day: '2-digit',
      month: '2-digit',
      year: '2-digit',
    });
  }

  protected recurrenceLabel(value: string | null | undefined): string {
    return (
      {
        OneTime: 'Único',
        Daily: 'Diário',
        Weekly: 'Semanal',
        Monthly: 'Mensal',
        Quarterly: 'Trimestral',
        SemiAnnual: 'Semestral',
        Annual: 'Anual',
      }[value ?? 'OneTime'] ?? 'Único'
    );
  }

  /** Os quatro recortes de status, no formato do `app-filter-chips`. O id vazio e "Todas". */
  protected readonly statusChips: readonly FilterChipItem[] = [
    { id: '', label: 'Todas' },
    { id: 'Open', label: 'Abertas' },
    { id: 'Won', label: 'Ganhas' },
    { id: 'Lost', label: 'Perdidas' },
  ];

  /**
   * O componente devolve `string`; `applyStatus` aceita apenas os status conhecidos. Estreitar
   * aqui e melhor que um cast: se um chip novo entrar na lista sem existir no dominio, ele e
   * ignorado em vez de virar um filtro invalido na URL.
   */
  protected applyStatusById(id: string): void {
    const chip = this.statusChips.find((candidate) => candidate.id === id);
    if (!chip) return;
    this.applyStatus(chip.id as '' | OpportunityStatus);
  }

  protected applyStatus(status: '' | OpportunityStatus): void {
    this.filtersForm.get('status')?.setValue(status);
    this.applyFilters();
  }

  protected applyFilters(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        page: 1,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  protected clearFilters(): void {
    this.filtersForm.reset({
      query: '',
      status: '',
      stageId: '',
      companyId: '',
      ownerId: '',
      from: '',
      to: '',
    });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page: 1, pageSize: this.pageSize, sortBy: 'updatedAt', sortDir: 'desc' },
    });
  }

  protected changePage(page: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        page,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  protected changeSort(sort: DataTableSort): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        page: 1,
        pageSize: this.pageSize,
        sortBy: sort.sortBy,
        sortDir: sort.sortDir,
      },
    });
  }

  /** Uma busca por vez — ver `LatestRequest`. */
  private readonly opportunitiesRequest = new LatestRequest<OpportunityPage | null>(
    this.destroyRef,
    (page) => {
      this.page.set(page);
      this.loading.set(false);
    },
  );

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.opportunitiesRequest.run(() =>
      this.opportunities
        .search({
          ...this.serviceFilters(),
          page: this.currentPage,
          pageSize: this.pageSize,
          sortBy: this.sortBy,
          sortDir: this.sortDir,
        })
        .pipe(
          catchError(() => {
            this.errorMessage.set('Não foi possível carregar as oportunidades.');
            return of(null);
          }),
        ),
    );
  }

  private filterQueryParams(): Params {
    const value = this.filtersForm.getRawValue();
    return {
      query: value.query || null,
      status: value.status || null,
      stageId: value.stageId || null,
      companyId: value.companyId || null,
      ownerId: this.auth.can('users.read') ? value.ownerId || null : null,
      from: value.from || null,
      to: value.to || null,
    };
  }

  private serviceFilters(): OpportunityFilters {
    const value = this.filtersForm.getRawValue();
    return {
      query: value.query || null,
      status: (value.status || null) as OpportunityStatus | null,
      stageId: value.stageId || null,
      companyId: value.companyId || null,
      ownerId: this.auth.can('users.read') ? value.ownerId || null : null,
      from: value.from || null,
      to: value.to || null,
    };
  }

  private initials(value: string | null | undefined): string {
    if (!value) {
      return '?';
    }

    return value
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0] ?? '')
      .join('')
      .toUpperCase();
  }

  private ownerOption(ownerId: string | null | undefined): OwnerOption | undefined {
    return ownerId ? this.ownerOptions().find((owner) => owner.id === ownerId) : undefined;
  }
}
