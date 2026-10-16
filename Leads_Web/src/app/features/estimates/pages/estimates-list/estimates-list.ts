import { Component, DestroyRef, inject, signal } from '@angular/core';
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
import { PageHeader } from '@shared/ui/page-header/page-header';
import { cleanQueryParams } from '@shared/utils/query-param.utils';

import type { EstimateDto, EstimateFilters } from '../../models/estimates.models';
import { EstimatesService } from '../../services/estimates.service';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { EstimateStatusBadge } from '../../components/estimate-status-badge/estimate-status-badge';
import { pageFromUrl, pageSizeFromUrl, sortFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { SortableHeader } from '@shared/ui/data-table-shell/sortable-header/sortable-header';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';

/**
 * As colunas que esta listagem realmente ordena.
 *
 * A URL e entrada de fora: sem essa lista, `?sortBy=` com qualquer texto chegava a API como
 * pedido legitimo, e o `as` na leitura dizia ao compilador que estava tudo certo.
 */
const SORT_COLUMNS = ['createdAt'] as const;

type SortColumn = (typeof SORT_COLUMNS)[number];

@Component({
  selector: 'app-estimates-list-page',
  imports: [ActionButton, DataTableShell, DateTimePipe, DateValuePipe, EstimateStatusBadge, FilterBar, MoneyPipe, OpportunitySelect, OwnerAvatar, PageHeader, ReactiveFormsModule, RouterLink, SelectField, SortableHeader],
  templateUrl: './estimates-list.html',
  styleUrl: './estimates-list.scss',
})
export class EstimatesListPage {
  protected readonly statusOptions: readonly SelectOption[] = [
    { value: 'Draft', label: 'Rascunho' },
    { value: 'Approved', label: 'Aprovado' },
  ];

  private readonly estimates = inject(EstimatesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly opportunities = inject(OpportunitiesService);
  private readonly users = inject(UsersLookupService);
  protected readonly auth = inject(AuthService);

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly rows = signal<readonly EstimateDto[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(20);
  protected readonly sortBy = signal<SortColumn>('createdAt');
  protected readonly sortDir = signal<'asc' | 'desc'>('desc');
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);
  private readonly opportunityOwners = signal<ReadonlyMap<string, string>>(new Map());

  protected readonly filters = new FormGroup({
    opportunityId: new FormControl('', { nonNullable: true }),
    status: new FormControl('', { nonNullable: true }),
  });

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
        const owners = new Map<string, string>();
        for (const opportunity of page.items ?? []) {
          if (opportunity.id && opportunity.ownerUserId) {
            owners.set(opportunity.id, opportunity.ownerUserId);
          }
        }
        this.opportunityOwners.set(owners);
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
          opportunityId: params.get('opportunityId') || '',
          status: params.get('status') || '',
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
    this.filters.reset({ opportunityId: '', status: '' });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { opportunityId: null, status: null, page: 1 },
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

  protected activeCount(): number {
    return this.rows().filter((estimate) => estimate.status === 'Draft').length;
  }

  protected approvedCount(): number {
    return this.rows().filter((estimate) => estimate.status === 'Approved').length;
  }

  protected draftCount(): number {
    return this.activeCount();
  }

  protected sentValue(): number {
    return this.rows().reduce(
      (sum, estimate) => sum + (estimate.finalPrice ?? estimate.totalPrice ?? 0),
      0,
    );
  }

  protected approvedValue(): number {
    return this.rows()
      .filter((estimate) => estimate.status === 'Approved')
      .reduce((sum, estimate) => sum + (estimate.finalPrice ?? estimate.totalPrice ?? 0), 0);
  }

  protected winRate(): number {
    const total = this.rows().length;
    return total ? Math.round((this.approvedCount() / total) * 100) : 0;
  }

  protected code(estimate: EstimateDto): string {
    const compactId = estimate.id?.replace(/-/g, '').slice(-4).toUpperCase();
    return `EST-${compactId || String(estimate.version ?? 1).padStart(4, '0')}`;
  }

  protected title(estimate: EstimateDto): string {
    return estimate.notes?.split('\n')[0]?.trim() || `Estimativa v${estimate.version ?? 1}`;
  }

  protected subtitle(estimate: EstimateDto): string {
    return estimate.opportunityId
      ? `Oportunidade ${estimate.opportunityId}`
      : 'Oportunidade sem vínculo';
  }

  protected ownerId(estimate: EstimateDto): string | null {
    return (
      estimate.ownerUserId ??
      (estimate.opportunityId ? this.opportunityOwners().get(estimate.opportunityId) : null) ??
      null
    );
  }

  protected ownerLabel(estimate: EstimateDto): string {
    if (estimate.ownerName) return estimate.ownerName;
    const ownerId = this.ownerId(estimate);
    if (!ownerId) return 'Sem responsável';
    return (
      this.ownerOptions().find((owner) => owner.id === ownerId)?.label ??
      'Responsável não encontrado'
    );
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    const raw = this.filters.getRawValue();
    const request: EstimateFilters = {
      page: this.page(),
      pageSize: this.pageSize(),
      opportunityId: raw.opportunityId || null,
      status: raw.status as EstimateFilters['status'],
      sortBy: this.sortBy(),
      sortDir: this.sortDir(),
    };

    this.estimates
      .search(request)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar estimativas.');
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

  protected ownerOption(estimate: EstimateDto): OwnerOption | null {
    const ownerId = this.ownerId(estimate);

    if (!ownerId) {
      return null;
    }

    return this.ownerOptions().find((owner) => owner.id === ownerId) ?? null;
  }

  protected ownerEmail(estimate: EstimateDto): string | null {
    const owner = this.ownerOption(estimate) as
      | (OwnerOption & {
          email?: string | null;
        })
      | null;

    return owner?.email ?? null;
  }

  protected ownerRoles(estimate: EstimateDto): readonly string[] {
    const owner = this.ownerOption(estimate) as
      | (OwnerOption & {
          roles?: readonly string[] | null;
        })
      | null;

    return owner?.roles ?? [];
  }
}
