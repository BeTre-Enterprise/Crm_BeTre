import { Component, DestroyRef, inject, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell, type DataTableSort } from '@shared/ui/data-table-shell/data-table-shell';
import { EntityAvatar } from '@shared/ui/entity-avatar/entity-avatar';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { StatusPill } from '@shared/ui/status-pill/status-pill';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';

import { CompanySelect } from '../../../companies/components/company-select/company-select';
import {
  CONTACT_SORT_COLUMNS,
  type ContactDto,
  type ContactFilters,
  type ContactPage,
  type ContactSortColumn,
} from '../../models/contacts.models';
import { ContactsService } from '../../services/contacts.service';
import { SortableHeader } from '@shared/ui/data-table-shell/sortable-header/sortable-header';
import { pageFromUrl, pageSizeFromUrl, sortFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';

type ContactsFilterForm = FormGroup<{
  query: FormControl<string>;
  companyId: FormControl<string>;
  ownerId: FormControl<string>;
}>;

@Component({
  selector: 'app-contacts-list-page',
  imports: [ActionButton, CanDirective, CompanySelect, DataTableShell, DateValuePipe, EntityAvatar, FilterBar, OwnerAvatar, PageHeader, ReactiveFormsModule, RouterLink, SelectField, SortableHeader, StatusPill, TextField],
  templateUrl: './contacts-list.html',
  styleUrl: './contacts-list.scss',
})
export class ContactsListPage {
  private readonly contacts = inject(ContactsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly users = inject(UsersLookupService);
  protected readonly auth = inject(AuthService);

  protected readonly filtersForm: ContactsFilterForm = new FormGroup({
    query: new FormControl('', { nonNullable: true }),
    companyId: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
  });

  protected readonly page = signal<ContactPage | null>(null);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);

  /** Vocabulario do filtro de responsavel, traduzido uma vez para o SelectField. */
  protected readonly ownerSelectOptions = computed<readonly SelectOption[]>(() =>
    this.ownerOptions().map((owner) => ({ value: owner.id, label: owner.label })),
  );
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected currentPage = 1;
  protected pageSize = 20;
  protected sortBy: ContactSortColumn = 'name';
  protected sortDir: DataTableSort['sortDir'] = 'asc';

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.currentPage = pageFromUrl(params);
      this.pageSize = pageSizeFromUrl(params);
      const sort = sortFromUrl(params, CONTACT_SORT_COLUMNS, { sortBy: 'name', sortDir: 'asc' });
      this.sortBy = sort.sortBy;
      this.sortDir = sort.sortDir;
      this.filtersForm.setValue(
        {
          query: params.get('query') ?? '',
          companyId: params.get('companyId') ?? '',
          ownerId: params.get('ownerId') ?? '',
        },
        { emitEvent: false },
      );
      this.load();
    });
  }

  protected items(): readonly ContactDto[] {
    return this.page()?.items ?? [];
  }

  protected ownerLabel(ownerId: string | null | undefined, ownerName?: string | null): string {
    if (ownerName) {
      return ownerName;
    }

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

  protected primaryCount(): number {
    return this.items().filter((contact) => contact.isPrimary).length;
  }

  protected unassignedCount(): number {
    return this.items().filter((contact) => !contact.ownerUserId && !contact.ownerName).length;
  }

  protected contactInitials(contact: ContactDto): string {
    return this.initials(contact.name || contact.email || contact.phone || '?');
  }

  protected contactMeta(contact: ContactDto): string {
    return contact.title || contact.email || contact.phone || contact.whatsApp || '-';
  }

  protected emailLabel(contact: ContactDto): string {
    return contact.email || '-';
  }

  protected phoneLabel(contact: ContactDto): string {
    return contact.phone || contact.whatsApp || '-';
  }

  protected titleLabel(contact: ContactDto): string {
    return contact.title || '-';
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

  /** Qualquer filtro preenchido muda o significado de uma listagem vazia. */
  protected hasActiveFilters(): boolean {
    const value = this.filtersForm.getRawValue();
    return Boolean(value.query || value.companyId || value.ownerId);
  }

  protected activeAdvancedFilters(): number {
    const value = this.filtersForm.getRawValue();
    return [value.companyId, value.ownerId].filter(Boolean).length;
  }

  protected clearFilters(): void {
    this.filtersForm.reset({ query: '', companyId: '', ownerId: '' });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page: 1, pageSize: this.pageSize, sortBy: 'name', sortDir: 'asc' },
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

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.contacts
      .search({
        ...this.serviceFilters(),
        page: this.currentPage,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar os contatos.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => this.page.set(page));
  }

  private filterQueryParams(): Params {
    const value = this.filtersForm.getRawValue();
    return {
      query: value.query || null,
      companyId: value.companyId || null,
      ownerId: this.auth.can('users.read') ? value.ownerId || null : null,
    };
  }

  private serviceFilters(): ContactFilters {
    const value = this.filtersForm.getRawValue();
    return {
      query: value.query || null,
      companyId: value.companyId || null,
      ownerId: this.auth.can('users.read') ? value.ownerId || null : null,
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
