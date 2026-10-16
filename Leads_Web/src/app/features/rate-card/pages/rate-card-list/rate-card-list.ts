import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell } from '@shared/ui/data-table-shell/data-table-shell';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { MoneyValue } from '@shared/ui/value/money-value';

import { LaborRoleSelect } from '../../components/labor-role-select/labor-role-select';
import { RateCardStatusBadge } from '../../components/rate-card-status-badge/rate-card-status-badge';
import {
  rateCardStatus,
  type RateCardFilters,
  type RateCardRateDto,
} from '../../models/rate-card.models';
import { RateCardService } from '../../services/rate-card.service';
import { pageFromUrl, pageSizeFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

@Component({
  selector: 'app-rate-card-list-page',
  imports: [ActionButton, DataTableShell, DateField, DateValuePipe, FilterBar, LaborRoleSelect, MoneyValue, PageHeader, RateCardStatusBadge, ReactiveFormsModule, RouterLink, SelectField, TextField],
  templateUrl: './rate-card-list.html',
  styleUrl: './rate-card-list.scss',
})
export class RateCardListPage {
  protected readonly statusOptions: readonly SelectOption[] = [
    { value: 'current', label: 'Vigente' },
    { value: 'future', label: 'Futuro' },
    { value: 'expired', label: 'Expirado' },
  ];

  private readonly rateCard = inject(RateCardService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);
  protected readonly status = rateCardStatus;

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly rows = signal<readonly RateCardRateDto[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(20);

  protected readonly filters = new FormGroup({
    laborRoleId: new FormControl('', { nonNullable: true }),
    currency: new FormControl('BRL', { nonNullable: true }),
    referenceDate: new FormControl('', { nonNullable: true }),
    status: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.page.set(pageFromUrl(params));
      this.pageSize.set(pageSizeFromUrl(params));
      this.filters.patchValue(
        {
          laborRoleId: params.get('laborRoleId') || '',
          currency: params.get('currency') || 'BRL',
          referenceDate: params.get('referenceDate') || '',
          status: params.get('status') || '',
        },
        { emitEvent: false },
      );
      this.load();
    });
  }

  protected roleChanged(roleId: string): void {
    this.filters.controls.laborRoleId.setValue(roleId);
  }

  protected applyFilters(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { ...this.filters.getRawValue(), page: 1, pageSize: this.pageSize() },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    this.filters.reset({ laborRoleId: '', currency: 'BRL', referenceDate: '', status: '' });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        laborRoleId: null,
        currency: null,
        referenceDate: null,
        status: null,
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

  protected visibleRows(): readonly RateCardRateDto[] {
    const selectedStatus = this.filters.controls.status.value;
    return selectedStatus
      ? this.rows().filter((rate) => rateCardStatus(rate) === selectedStatus)
      : this.rows();
  }

  protected visibleTotal(): number {
    return this.filters.controls.status.value ? this.visibleRows().length : this.total();
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    const raw = this.filters.getRawValue();
    const request: RateCardFilters = {
      page: this.page(),
      pageSize: this.pageSize(),
      laborRoleId: raw.laborRoleId || null,
      currency: raw.currency || null,
      referenceDate: raw.referenceDate || null,
      sortBy: 'validFrom',
      sortDir: 'desc',
    };

    this.rateCard
      .searchRates(request)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a tabela de preços.');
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
