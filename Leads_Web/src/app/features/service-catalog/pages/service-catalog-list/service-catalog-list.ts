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

import { ServiceCatalogStatusBadge } from '../../components/service-catalog-status-badge/service-catalog-status-badge';
import type {
  ServiceCatalogCategory,
  ServiceCatalogFilters,
  ServiceCatalogItemDto,
} from '../../models/service-catalog.models';
import {
  SERVICE_CATALOG_CATEGORIES,
  serviceCatalogCategoryLabel,
  serviceCatalogUnitLabel,
} from '../../models/service-catalog.models';
import { ServiceCatalogService } from '../../services/service-catalog.service';
import { pageFromUrl, pageSizeFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-service-catalog-list-page',
  imports: [
    ActionButton,
    DataTableShell,
    DateValuePipe,
    FilterBar,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    ServiceCatalogStatusBadge,
    TextField,
  ],
  templateUrl: './service-catalog-list.html',
  styleUrl: './service-catalog-list.scss',
})
export class ServiceCatalogListPage {
  private readonly serviceCatalog = inject(ServiceCatalogService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  protected readonly categories = SERVICE_CATALOG_CATEGORIES;
  protected readonly categoryLabel = serviceCatalogCategoryLabel;

  protected readonly categoryOptions: readonly SelectOption[] = SERVICE_CATALOG_CATEGORIES.map(
    (category) => ({ value: category, label: serviceCatalogCategoryLabel(category) }),
  );

  protected readonly activeOptions: readonly SelectOption[] = [
    { value: 'true', label: 'Ativos' },
    { value: 'false', label: 'Inativos' },
  ];
  protected readonly unitLabel = serviceCatalogUnitLabel;
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly rows = signal<readonly ServiceCatalogItemDto[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(20);

  protected readonly filters = new FormGroup({
    query: new FormControl('', { nonNullable: true }),
    category: new FormControl('', { nonNullable: true }),
    isActive: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.page.set(pageFromUrl(params));
      this.pageSize.set(pageSizeFromUrl(params));
      this.filters.patchValue(
        {
          query: params.get('query') || '',
          category: params.get('category') || '',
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
    this.filters.reset({ query: '', category: '', isActive: '' });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { query: null, category: null, isActive: null, page: 1 },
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

  protected tags(item: ServiceCatalogItemDto): readonly string[] {
    return (item.tags ?? '')
      .split(',')
      .map((tag) => tag.trim())
      .filter(Boolean);
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    const raw = this.filters.getRawValue();
    const request: ServiceCatalogFilters = {
      page: this.page(),
      pageSize: this.pageSize(),
      query: raw.query || null,
      category: (raw.category || null) as ServiceCatalogCategory | null,
      isActive: raw.isActive === '' ? null : raw.isActive === 'true',
      sortBy: 'createdAt',
      sortDir: 'desc',
    };

    this.serviceCatalog
      .search(request)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o catálogo de serviços.');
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
