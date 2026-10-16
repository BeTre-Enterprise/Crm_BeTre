import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { OpportunitySelect } from '@features/opportunities/components/opportunity-select/opportunity-select';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell, DataTableSort } from '@shared/ui/data-table-shell/data-table-shell';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { cleanQueryParams } from '@shared/utils/query-param.utils';

import {
  proposalCode,
  type ProposalDto,
  type ProposalFilters,
} from '../../models/proposals.models';
import { ProposalsService } from '../../services/proposals.service';
import { ProposalStatusBadge } from '../../components/proposal-status-badge/proposal-status-badge';
import { proposalStatusLabel } from '../../models/proposal-status';
import { pageFromUrl, pageSizeFromUrl, sortFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { SortableHeader } from '@shared/ui/data-table-shell/sortable-header/sortable-header';
import { RelativeDatePipe } from '@shared/pipes/relative-date.pipe';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { DateField } from '@shared/ui/forms/date-field/date-field';

/**
 * As colunas que esta listagem realmente ordena.
 *
 * A URL e entrada de fora: sem essa lista, `?sortBy=` com qualquer texto chegava a API como
 * pedido legitimo, e o `as` na leitura dizia ao compilador que estava tudo certo.
 */
const SORT_COLUMNS = ['createdAt'] as const;

type SortColumn = (typeof SORT_COLUMNS)[number];

@Component({
  selector: 'app-proposals-list-page',
  imports: [ActionButton, DataTableShell, DateField, DateValuePipe, FilterBar, MoneyPipe, OpportunitySelect, OwnerAvatar, PageHeader, ProposalStatusBadge, ReactiveFormsModule, RelativeDatePipe, RouterLink, SelectField, SortableHeader, TextField],
  templateUrl: './proposals-list.html',
  styleUrl: './proposals-list.scss',
})
export class ProposalsListPage {
  private readonly proposals = inject(ProposalsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly opportunities = inject(OpportunitiesService);
  private readonly users = inject(UsersLookupService);
  protected readonly auth = inject(AuthService);

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly rows = signal<readonly ProposalDto[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(20);
  protected readonly sortBy = signal<SortColumn>('createdAt');
  protected readonly sortDir = signal<'asc' | 'desc'>('desc');
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);

  protected readonly ownerSelectOptions = computed<readonly SelectOption[]>(() =>
    this.ownerOptions().map((owner) => ({ value: owner.id, label: owner.label })),
  );

  protected readonly statusOptions: readonly SelectOption[] = [
    { value: 'Draft', label: 'Rascunho' },
    { value: 'Sent', label: 'Enviada' },
    { value: 'Accepted', label: 'Assinada' },
    { value: 'Rejected', label: 'Rejeitada' },
    { value: 'Expired', label: 'Expirada' },
  ];
  private readonly opportunityContext = signal<
    ReadonlyMap<string, { title?: string | null; company?: string | null; ownerId?: string | null }>
  >(new Map());

  protected readonly filters = new FormGroup({
    query: new FormControl('', { nonNullable: true }),
    opportunityId: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
    status: new FormControl('', { nonNullable: true }),
    validUntilFrom: new FormControl('', { nonNullable: true }),
    validUntilTo: new FormControl('', { nonNullable: true }),
    sentAtFrom: new FormControl('', { nonNullable: true }),
    sentAtTo: new FormControl('', { nonNullable: true }),
    totalFrom: new FormControl('', { nonNullable: true }),
    totalTo: new FormControl('', { nonNullable: true }),
  });
  protected readonly visibleRows = computed(() =>
    this.rows().filter((row) => this.matchesFilters(row)),
  );

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.opportunities
      .search({ page: 1, pageSize: 500, sortBy: 'updatedAt', sortDir: 'desc' })
      .pipe(
        catchError(() => of({ items: [] })),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => {
        const context = new Map<
          string,
          { title?: string | null; company?: string | null; ownerId?: string | null }
        >();

        for (const opportunity of page.items ?? []) {
          if (!opportunity.id) continue;
          context.set(opportunity.id, {
            title: opportunity.title,
            company: opportunity.companyName,
            ownerId: opportunity.ownerUserId,
          });
        }

        this.opportunityContext.set(context);
      });

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.page.set(pageFromUrl(params));
      this.pageSize.set(pageSizeFromUrl(params));
      const sort = sortFromUrl(params, SORT_COLUMNS, {
        sortBy: 'createdAt',
        sortDir: 'desc',
      });
      this.sortBy.set(sort.sortBy);
      this.sortDir.set(sort.sortDir);
      this.filters.patchValue(
        {
          query: params.get('query') || '',
          opportunityId: params.get('opportunityId') || '',
          ownerId: params.get('ownerId') || '',
          status: params.get('status') || '',
          validUntilFrom: params.get('validUntilFrom') || '',
          validUntilTo: params.get('validUntilTo') || '',
          sentAtFrom: params.get('sentAtFrom') || '',
          sentAtTo: params.get('sentAtTo') || '',
          totalFrom: params.get('totalFrom') || '',
          totalTo: params.get('totalTo') || '',
        },
        { emitEvent: false },
      );
      this.load();
    });
  }

  protected applyFilters(): void {
    const value = this.filters.getRawValue();
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: cleanQueryParams({
        ...value,
        page: 1,
        pageSize: this.pageSize(),
        sortBy: this.sortBy(),
        sortDir: this.sortDir(),
      }),
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    this.filters.reset({
      query: '',
      opportunityId: '',
      ownerId: '',
      status: '',
      validUntilFrom: '',
      validUntilTo: '',
      sentAtFrom: '',
      sentAtTo: '',
      totalFrom: '',
      totalTo: '',
    });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        query: null,
        opportunityId: null,
        ownerId: null,
        status: null,
        validUntilFrom: null,
        validUntilTo: null,
        sentAtFrom: null,
        sentAtTo: null,
        totalFrom: null,
        totalTo: null,
        page: 1,
      },
      queryParamsHandling: 'merge',
    });
  }

  protected changePage(page: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page },
      queryParamsHandling: 'merge',
    });
  }

  protected changeSort(sort: DataTableSort): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { sortBy: sort.sortBy, sortDir: sort.sortDir, page: 1 },
      queryParamsHandling: 'merge',
    });
  }

  protected applyStatus(status: ProposalFilters['status']): void {
    this.filters.controls.status.setValue(status ?? '');
    this.applyFilters();
  }

  /**
   * O status que vale hoje, com o vencimento aplicado.
   *
   * `status` é o que está gravado; vencer acontece sozinho quando a data passa, e a API deriva
   * `effectiveStatus` para que cada tela não refaça a conta do seu jeito.
   */
  protected effectiveStatus(proposal: ProposalDto): string {
    return proposal.effectiveStatus ?? proposal.status ?? 'Draft';
  }

  /**
   * O que fazer com esta proposta agora.
   *
   * A lista respondia "qual é o status"; quem abre a lista de manhã quer a outra pergunta.
   * Sem isso, decidir a fila do dia exigia abrir cada proposta para lembrar o que cada estado
   * significa na prática.
   */
  protected nextAction(proposal: ProposalDto): string {
    switch (this.effectiveStatus(proposal)) {
      case 'Draft':
        return 'Revisar e enviar';
      case 'Sent':
        return 'Aguardando o cliente';
      case 'Expired':
        return 'Abrir nova versão';
      case 'Rejected':
        return 'Renegociar ou encerrar';
      case 'Cancelled':
        return 'Retomar com nova versão';
      case 'Accepted':
        return 'Fechada';
      default:
        return '—';
    }
  }

  protected code(proposal: ProposalDto): string {
    return proposalCode(proposal);
  }

  protected title(proposal: ProposalDto): string {
    return (
      proposal.opportunityTitle ||
      this.context(proposal)?.title ||
      proposal.notes?.split('\n')[0]?.trim() ||
      `Proposta v${proposal.version ?? 1}`
    );
  }

  protected subtitle(proposal: ProposalDto): string {
    const company = proposal.companyName || this.context(proposal)?.company;
    return `${company || 'Oportunidade sem empresa'} · v${proposal.version ?? 1}`;
  }

  protected ownerId(proposal: ProposalDto): string | null {
    return proposal.ownerUserId || this.context(proposal)?.ownerId || null;
  }

  protected ownerLabel(proposal: ProposalDto): string {
    const ownerId = this.ownerId(proposal);
    if (!ownerId) return 'Sem responsável';
    return this.ownerOption(ownerId)?.label ?? 'Responsável não encontrado';
  }

  protected ownerEmail(proposal: ProposalDto): string {
    return this.ownerOption(this.ownerId(proposal))?.email ?? '';
  }

  protected ownerRoles(proposal: ProposalDto): readonly string[] {
    return this.ownerOption(this.ownerId(proposal))?.roles ?? [];
  }

  protected flowCount(): number {
    return this.rows().filter((proposal) => proposal.status === 'Sent').length;
  }

  protected signedCount(): number {
    return this.rows().filter((proposal) => proposal.status === 'Accepted').length;
  }

  protected signedValue(): number {
    return this.rows()
      .filter((proposal) => proposal.status === 'Accepted')
      .reduce((sum, proposal) => sum + (proposal.finalPrice ?? proposal.total ?? 0), 0);
  }

  protected draftCount(): number {
    return this.rows().filter((proposal) => proposal.status === 'Draft').length;
  }

  protected rejectedCount(): number {
    return this.rows().filter((proposal) => proposal.status === 'Rejected').length;
  }

  protected sentCount(): number {
    return this.rows().filter((proposal) => proposal.status === 'Sent').length;
  }

  protected conversionRate(): number {
    const decided = this.signedCount() + this.rejectedCount();
    return decided ? Math.round((this.signedCount() / decided) * 100) : 0;
  }

  protected averageValue(): number {
    return this.rows().length
      ? this.rows().reduce(
          (sum, proposal) => sum + (proposal.finalPrice ?? proposal.total ?? 0),
          0,
        ) / this.rows().length
      : 0;
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    const raw = this.filters.getRawValue();
    const request: ProposalFilters = {
      page: this.page(),
      pageSize: this.pageSize(),
      opportunityId: raw.opportunityId || null,
      status: raw.status as ProposalFilters['status'],
      sortBy: this.sortBy(),
      sortDir: this.sortDir(),
    };

    this.proposals
      .search(request)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar propostas.');
          return of({ items: [], total: 0 });
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => {
        this.rows.set(page.items ?? []);
        this.total.set(page.total ?? 0);
      });
  }

  private matchesFilters(proposal: ProposalDto): boolean {
    const raw = this.filters.getRawValue();
    const ownerId = this.ownerId(proposal);
    const total = proposal.finalPrice ?? proposal.total ?? 0;
    const query = this.normalize(raw.query);
    const searchable = [
      this.code(proposal),
      this.title(proposal),
      proposal.opportunityTitle,
      this.context(proposal)?.title,
      proposal.companyName,
      this.context(proposal)?.company,
      this.ownerLabel(proposal),
      this.ownerEmail(proposal),
      proposalStatusLabel(proposal.status),
      proposal.notes,
    ];

    return (
      (!query || searchable.some((value) => this.normalize(value).includes(query))) &&
      (!raw.ownerId || ownerId === raw.ownerId) &&
      this.matchesRange(proposal.validUntil, raw.validUntilFrom, raw.validUntilTo) &&
      this.matchesRange(proposal.sentAt, raw.sentAtFrom, raw.sentAtTo) &&
      (!raw.totalFrom || total >= Number(raw.totalFrom)) &&
      (!raw.totalTo || total <= Number(raw.totalTo))
    );
  }

  private matchesRange(value: string | null | undefined, from: string, to: string): boolean {
    if (!from && !to) return true;
    if (!value) return false;
    const day = value.substring(0, 10);
    return (!from || day >= from) && (!to || day <= to);
  }

  private normalize(value: unknown): string {
    return String(value ?? '')
      .normalize('NFD')
      .replace(/\p{Diacritic}/gu, '')
      .toLowerCase();
  }

  private context(
    proposal: ProposalDto,
  ): { title?: string | null; company?: string | null; ownerId?: string | null } | undefined {
    return proposal.opportunityId
      ? this.opportunityContext().get(proposal.opportunityId)
      : undefined;
  }

  private ownerOption(ownerId: string | null | undefined): OwnerOption | undefined {
    return ownerId ? this.ownerOptions().find((owner) => owner.id === ownerId) : undefined;
  }
}
