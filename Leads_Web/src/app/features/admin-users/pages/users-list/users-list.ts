import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell } from '@shared/ui/data-table-shell/data-table-shell';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { PageHeader } from '@shared/ui/page-header/page-header';

import { UserRolesDisplay } from '../../components/user-roles-display/user-roles-display';
import { UserStatusBadge } from '../../components/user-status-badge/user-status-badge';
import {
  roleLabel,
  USER_ROLES,
  type UserDto,
  type UserFilters,
} from '../../models/admin-users.models';
import { AdminUsersService } from '../../services/admin-users.service';
import { CanDirective } from '@shared/directives/can.directive';
import { pageFromUrl, pageSizeFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-users-list-page',
  imports: [
    ActionButton,
    CanDirective,
    DataTableShell,
    DateValuePipe,
    FilterBar,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    TextField,
    UserRolesDisplay,
    UserStatusBadge,
  ],
  templateUrl: './users-list.html',
  styleUrl: './users-list.scss',
})
export class UsersListPage {
  protected readonly roleOptions: readonly SelectOption[] = USER_ROLES.map((role) => ({
    value: role,
    label: roleLabel(role),
  }));

  protected readonly activeOptions: readonly SelectOption[] = [
    { value: 'true', label: 'Ativos' },
    { value: 'false', label: 'Inativos' },
  ];

  private readonly users = inject(AdminUsersService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly availableRoles = USER_ROLES;
  protected readonly roleLabel = roleLabel;
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly rows = signal<readonly UserDto[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(20);

  protected readonly filters = new FormGroup({
    query: new FormControl('', { nonNullable: true }),
    isActive: new FormControl('', { nonNullable: true }),
    role: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.page.set(pageFromUrl(params));
      this.pageSize.set(pageSizeFromUrl(params));
      this.filters.patchValue(
        {
          query: params.get('query') || '',
          isActive: params.get('isActive') || '',
          role: params.get('role') || '',
        },
        { emitEvent: false },
      );
      this.load();
    });
  }

  protected applyFilters(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { ...this.filters.getRawValue(), page: 1, pageSize: this.pageSize() },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    this.filters.reset({ query: '', isActive: '', role: '' });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { query: null, isActive: null, role: null, page: 1 },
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

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    const raw = this.filters.getRawValue();
    const request: UserFilters = {
      page: this.page(),
      pageSize: this.pageSize(),
      query: raw.query || null,
      isActive: raw.isActive === '' ? null : raw.isActive === 'true',
      role: raw.role || null,
      sortBy: 'name',
      sortDir: 'asc',
    };

    this.users
      .search(request)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar os usuários.');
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
}
