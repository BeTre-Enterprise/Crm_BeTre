import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import type {
  ServiceCatalogCategory,
  ServiceCatalogDefaultUnit,
  ServiceCatalogItemDto,
  ServiceCatalogUpsertRequest,
} from '../../models/service-catalog.models';
import {
  SERVICE_CATALOG_CATEGORIES,
  SERVICE_CATALOG_UNITS,
  serviceCatalogCategoryLabel,
  serviceCatalogUnitLabel,
} from '../../models/service-catalog.models';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-service-catalog-form',
  imports: [FormErrorSummary, ReactiveFormsModule, SelectField, TextField, TextareaField],
  templateUrl: './service-catalog-form.html',
  styleUrl: './service-catalog-form.scss',
})
export class ServiceCatalogForm implements OnChanges {
  @Input() item: ServiceCatalogItemDto | null = null;
  @Input() saving = false;
  @Input() apiErrors: readonly string[] = [];

  @Output() readonly submitted = new EventEmitter<ServiceCatalogUpsertRequest>();
  @Output() readonly cancelled = new EventEmitter<void>();

  protected readonly categories = SERVICE_CATALOG_CATEGORIES;
  protected readonly units = SERVICE_CATALOG_UNITS;
  protected readonly categoryLabel = serviceCatalogCategoryLabel;
  protected readonly unitLabel = serviceCatalogUnitLabel;

  protected readonly categoryOptions: readonly SelectOption[] = SERVICE_CATALOG_CATEGORIES.map(
    (category) => ({ value: category, label: serviceCatalogCategoryLabel(category) }),
  );

  protected readonly unitOptions: readonly SelectOption[] = SERVICE_CATALOG_UNITS.map((unit) => ({
    value: unit,
    label: serviceCatalogUnitLabel(unit),
  }));

  protected readonly form = new FormGroup({
    code: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(40)],
    }),
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(160)],
    }),
    category: new FormControl<ServiceCatalogCategory>('Software', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    defaultUnit: new FormControl<ServiceCatalogDefaultUnit>('Hour', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(2000)],
    }),
    tags: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(500)],
    }),
  });

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['item'] && this.item) {
      this.form.patchValue({
        code: this.item.code ?? '',
        name: this.item.name ?? '',
        category: this.item.category ?? 'Software',
        defaultUnit: this.item.defaultUnit ?? 'Hour',
        description: this.item.description ?? '',
        tags: this.item.tags ?? '',
      });
    }
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.submitted.emit({
      code: raw.code.trim().toUpperCase(),
      name: raw.name.trim(),
      category: raw.category,
      defaultUnit: raw.defaultUnit,
      description: raw.description.trim() || null,
      tags: raw.tags.trim() || null,
    });
  }
}
