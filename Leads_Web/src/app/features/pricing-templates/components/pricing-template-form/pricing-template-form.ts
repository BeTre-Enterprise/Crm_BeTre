import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import { MoneyPipe } from '@shared/pipes/money.pipe';

import type {
  PricingTemplateDto,
  PricingTemplateUpsertRequest,
} from '../../models/pricing-templates.models';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-pricing-template-form',
  imports: [FormErrorSummary, MoneyPipe, ReactiveFormsModule, TextField, TextareaField],
  templateUrl: './pricing-template-form.html',
  styleUrl: './pricing-template-form.scss',
})
export class PricingTemplateForm implements OnChanges {
  @Input() template: PricingTemplateDto | null = null;
  @Input() saving = false;
  @Input() apiErrors: readonly string[] = [];

  @Output() readonly submitted = new EventEmitter<PricingTemplateUpsertRequest>();
  @Output() readonly cancelled = new EventEmitter<void>();

  protected readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(160)],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(1000)],
    }),
    currency: new FormControl('BRL', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(3), Validators.maxLength(3)],
    }),
    defaultMarkupPercent: new FormControl<number | null>(0, [
      Validators.min(0),
      Validators.max(1000),
    ]),
    defaultDiscountAmount: new FormControl<number | null>(0, [Validators.min(0)]),
    defaultAdjustmentAmount: new FormControl<number | null>(0),
  });

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['template'] && this.template) {
      this.form.patchValue({
        name: this.template.name ?? '',
        description: this.template.description ?? '',
        currency: this.template.currency ?? 'BRL',
        defaultMarkupPercent: this.toPercent(this.template.defaultMarkupPercent),
        defaultDiscountAmount: this.template.defaultDiscountAmount ?? 0,
        defaultAdjustmentAmount: this.template.defaultAdjustmentAmount ?? 0,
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
      name: raw.name.trim(),
      description: raw.description.trim() || null,
      currency: raw.currency.trim().toUpperCase() || 'BRL',
      defaultMarkupPercent: this.fromPercent(raw.defaultMarkupPercent),
      defaultDiscountAmount: raw.defaultDiscountAmount ?? 0,
      defaultAdjustmentAmount: raw.defaultAdjustmentAmount ?? 0,
    });
  }

  private toPercent(value: number | null | undefined): number {
    return Number(((value ?? 0) * 100).toFixed(2));
  }

  private fromPercent(value: number | null | undefined): number {
    return value === null || value === undefined ? 0 : Number(value) / 100;
  }
}
