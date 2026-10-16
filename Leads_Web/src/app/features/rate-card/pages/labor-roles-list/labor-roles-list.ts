import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell } from '@shared/ui/data-table-shell/data-table-shell';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { PageHeader } from '@shared/ui/page-header/page-header';

import { LaborRoleStatusBadge } from '../../components/labor-role-status-badge/labor-role-status-badge';
import type { LaborRoleDto, LaborRoleFilters } from '../../models/rate-card.models';
import { RateCardService } from '../../services/rate-card.service';
import { pageFromUrl, pageSizeFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-labor-roles-list-page',
  imports: [
    ActionButton,
    DataTableShell,
    DateValuePipe,
    FilterBar,
    LaborRoleStatusBadge,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    TextField,
  ],
  templateUrl: './labor-roles-list.html',
  styleUrl: './labor-roles-list.scss',
})
export class LaborRolesListPage {
  protected readonly activeOptions: readonly SelectOption[] = [
    { value: 'true', label: 'Ativos' },
    { value: 'false', label: 'Inativos' },
  ];

  private readonly rateCard = inject(RateCardService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly rows = signal<readonly LaborRoleDto[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(20);
  protected readonly reactivatingId = signal<string | null>(null);

  protected readonly filters = new FormGroup({
    query: new FormControl('', { nonNullable: true }),
    isActive: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.page.set(pageFromUrl(params));
      this.pageSize.set(pageSizeFromUrl(params));
      this.filters.patchValue(
        {
          query: params.get('query') || '',
          isActive: params.get('isActive') || '',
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
    this.filters.reset({ query: '', isActive: '' });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { query: null, isActive: null, page: 1 },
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
    const request: LaborRoleFilters = {
      page: this.page(),
      pageSize: this.pageSize(),
      query: raw.query || null,
      isActive: raw.isActive === '' ? null : raw.isActive === 'true',
      sortBy: 'name',
      sortDir: 'asc',
    };

    this.rateCard
      .searchLaborRoles(request)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar os papéis de mão de obra.');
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

  /**
   * Devolve o papel a circulacao sem tirar a pessoa da lista.
   *
   * Sem dialogo: reativar e reversivel pelo mesmo botao ao lado, e confirmar uma acao que se
   * desfaz com um clique so ensina a ignorar confirmacoes.
   */
  protected reactivate(role: LaborRoleDto): void {
    if (this.reactivatingId() !== null) return;

    this.reactivatingId.set(role.id);
    this.rateCard
      .activateLaborRole(role.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Nao foi possivel reativar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => this.reactivatingId.set(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.rows.set(this.rows().map((row) => (row.id === updated.id ? updated : row)));
        this.toasts.success(
          'Papel reativado',
          'Ele volta a ser oferecido em estimativas e precos novos.',
        );
      });
  }
}
