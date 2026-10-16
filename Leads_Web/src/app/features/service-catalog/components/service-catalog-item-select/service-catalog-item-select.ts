import { Component, DestroyRef, forwardRef, inject, Input, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { catchError, of } from 'rxjs';

import type {
  ServiceCatalogCategory,
  ServiceCatalogItemDto,
} from '../../models/service-catalog.models';
import {
  serviceCatalogCategoryLabel,
  serviceCatalogUnitLabel,
} from '../../models/service-catalog.models';
import { ServiceCatalogService } from '../../services/service-catalog.service';
import type { SelectOption } from '@shared/ui/forms/select-option';
import { Listbox } from '@shared/ui/forms/listbox/listbox';

@Component({
  selector: 'app-service-catalog-item-select',
  imports: [Listbox],
  templateUrl: './service-catalog-item-select.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => ServiceCatalogItemSelect),
      multi: true,
    },
  ],
})
export class ServiceCatalogItemSelect implements ControlValueAccessor {
  private readonly serviceCatalog = inject(ServiceCatalogService);
  private readonly destroyRef = inject(DestroyRef);

  @Input() placeholder = 'Selecione um serviço do catálogo';
  @Input() category: ServiceCatalogCategory | null = null;
  @Input() activeOnly = true;

  protected readonly items = signal<readonly ServiceCatalogItemDto[]>([]);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: this.loading() ? 'Carregando catálogo...' : this.placeholder },
    ...this.items().map((item) => ({ value: item.id ?? '', label: this.optionLabel(item) })),
  ]);
  protected readonly loading = signal(false);
  protected value = '';
  protected disabled = false;

  private onChange: (value: string) => void = () => undefined;
  protected onTouched: () => void = () => undefined;

  constructor() {
    this.load();
  }

  writeValue(value: string | null): void {
    this.value = value ?? '';
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  protected update(value: string): void {
    this.value = value;
    this.onChange(value);
    this.onTouched();
  }

  protected optionLabel(item: ServiceCatalogItemDto): string {
    return `${item.code} - ${item.name} (${serviceCatalogCategoryLabel(item.category)} / ${serviceCatalogUnitLabel(item.defaultUnit)})`;
  }

  private load(): void {
    this.loading.set(true);
    this.serviceCatalog
      .search({
        page: 1,
        pageSize: 100,
        category: this.category,
        isActive: this.activeOnly ? true : null,
        sortBy: 'name',
        sortDir: 'asc',
      })
      .pipe(
        catchError(() => of({ items: [] })),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => {
        this.items.set(page.items ?? []);
        this.loading.set(false);
      });
  }
}
