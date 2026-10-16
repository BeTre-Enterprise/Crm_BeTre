import { Component, DestroyRef, inject, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { pageFromUrl, pageSizeFromUrl, sortFromUrl } from '@core/navigation/list-url-state';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell, type DataTableSort } from '@shared/ui/data-table-shell/data-table-shell';
import { EntityAvatar } from '@shared/ui/entity-avatar/entity-avatar';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { StatusPill } from '@shared/ui/status-pill/status-pill';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';

import {
  COMPANY_ARCHIVE_OPTIONS,
  COMPANY_SORT_COLUMNS,
  type CompanyDto,
  type CompanyFilters,
  type CompanyPage,
  type CompanySortColumn,
} from '../../models/companies.models';
import { CompaniesService } from '../../services/companies.service';
import { SortableHeader } from '@shared/ui/data-table-shell/sortable-header/sortable-header';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';

type CompaniesFilterForm = FormGroup<{
  query: FormControl<string>;
  ownerId: FormControl<string>;
  archived: FormControl<string>;
}>;

@Component({
  selector: 'app-companies-list-page',
  imports: [ActionButton, CanDirective, DataTableShell, DateValuePipe, EntityAvatar, FilterBar, OwnerAvatar, PageHeader, ReactiveFormsModule, RouterLink, SelectField, SortableHeader, StatusPill, TextField],
  templateUrl: './companies-list.html',
  styleUrl: './companies-list.scss',
})
export class CompaniesListPage {
  private readonly companies = inject(CompaniesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly users = inject(UsersLookupService);
  protected readonly auth = inject(AuthService);

  protected readonly archiveOptions = COMPANY_ARCHIVE_OPTIONS;
  protected readonly filtersForm: CompaniesFilterForm = new FormGroup({
    query: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
    archived: new FormControl('', { nonNullable: true }),
  });

  protected readonly page = signal<CompanyPage | null>(null);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);

  /** O vocabulario do filtro de responsavel, traduzido uma vez para o SelectField. */
  protected readonly ownerSelectOptions = computed<readonly SelectOption[]>(() =>
    this.ownerOptions().map((owner) => ({ value: owner.id, label: owner.label })),
  );
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected currentPage = 1;
  protected pageSize = 20;
  protected sortBy: CompanySortColumn = 'name';
  protected sortDir: DataTableSort['sortDir'] = 'asc';

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.currentPage = pageFromUrl(params);
      this.pageSize = pageSizeFromUrl(params);
      const sort = sortFromUrl(params, COMPANY_SORT_COLUMNS, { sortBy: 'name', sortDir: 'asc' });
      this.sortBy = sort.sortBy;
      this.sortDir = sort.sortDir;
      this.filtersForm.setValue(
        {
          query: params.get('query') ?? '',
          ownerId: params.get('ownerId') ?? '',
          archived: params.get('archived') ?? '',
        },
        { emitEvent: false },
      );
      this.load();
    });
  }

  protected items(): readonly CompanyDto[] {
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

  protected visibleCount(): number {
    return this.items().length;
  }

  protected unassignedCount(): number {
    return this.items().filter((company) => !company.ownerUserId).length;
  }

  protected companyInitials(company: CompanyDto): string {
    return this.initials(company.tradeName || company.name || company.cnpj || '?');
  }

  protected applyFilters(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.routeFilterParams(),
        page: 1,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  /** Qualquer filtro preenchido muda o significado de uma listagem vazia. */
  protected hasActiveFilters(): boolean {
    const value = this.filtersForm.getRawValue();
    return Boolean(value.query || value.ownerId || value.archived);
  }

  protected activeAdvancedFilters(): number {
    const value = this.filtersForm.getRawValue();
    return [value.ownerId, value.archived].filter(Boolean).length;
  }

  protected clearFilters(): void {
    this.filtersForm.reset({ query: '', ownerId: '', archived: '' });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page: 1, pageSize: this.pageSize, sortBy: 'name', sortDir: 'asc' },
    });
  }

  protected changePage(page: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.routeFilterParams(),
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
        ...this.routeFilterParams(),
        page: 1,
        pageSize: this.pageSize,
        sortBy: sort.sortBy,
        sortDir: sort.sortDir,
      },
    });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.companies
      .search({
        ...this.serviceFilters(),
        page: this.currentPage,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar as empresas.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => this.page.set(page));
  }

  private routeFilterParams(): Params {
    const value = this.filtersForm.getRawValue();
    return {
      query: value.query || null,
      ownerId: this.auth.can('users.read') ? value.ownerId || null : null,
      archived: value.archived || null,
    };
  }

  private serviceFilters(): CompanyFilters {
    const value = this.filtersForm.getRawValue();
    return {
      query: value.query || null,
      ownerId: this.auth.can('users.read') ? value.ownerId || null : null,
      isArchived: value.archived === 'archived' ? true : value.archived === 'all' ? null : false,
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
