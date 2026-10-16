import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell } from '@shared/ui/data-table-shell/data-table-shell';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { PageHeader } from '@shared/ui/page-header/page-header';

import { PricingTemplateStatusBadge } from '../../components/pricing-template-status-badge/pricing-template-status-badge';
import type {
  PricingTemplateDto,
  PricingTemplateFilters,
} from '../../models/pricing-templates.models';
import { PricingTemplatesService } from '../../services/pricing-templates.service';
import { pageFromUrl, pageSizeFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-pricing-templates-list-page',
  imports: [
    ActionButton,
    DataTableShell,
    DateValuePipe,
    FilterBar,
    MoneyPipe,
    PageHeader,
    PricingTemplateStatusBadge,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    TextField,
  ],
  templateUrl: './pricing-templates-list.html',
  styleUrl: './pricing-templates-list.scss',
})
export class PricingTemplatesListPage {
  protected readonly activeOptions: readonly SelectOption[] = [
    { value: 'true', label: 'Ativos' },
    { value: 'false', label: 'Inativos' },
  ];

  private readonly templates = inject(PricingTemplatesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly rows = signal<readonly PricingTemplateDto[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(20);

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
    const value = this.filters.getRawValue();
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { ...value, page: 1, pageSize: this.pageSize() },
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

  protected percent(value: number | null | undefined): string {
    return `${Number(((value ?? 0) * 100).toFixed(2))}%`;
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    const raw = this.filters.getRawValue();
    const request: PricingTemplateFilters = {
      page: this.page(),
      pageSize: this.pageSize(),
      query: raw.query || null,
      isActive: raw.isActive === '' ? null : raw.isActive === 'true',
    };

    this.templates
      .search(request)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar os templates de preço.');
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
