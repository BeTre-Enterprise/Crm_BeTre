import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import { MoneyPipe } from '@shared/pipes/money.pipe';
import { CurrencySelect } from '@shared/ui/currency-select/currency-select';
import { MoneyInput } from '@shared/ui/money-input/money-input';
import { LaborRoleSelect } from '../labor-role-select/labor-role-select';
import type { RateCardRateDto, RateCardUpsertRequest } from '../../models/rate-card.models';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { InlineMessage } from '@shared/ui/feedback/inline-message/inline-message';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

@Component({
  selector: 'app-rate-card-form',
  imports: [CurrencySelect, DateField, FormErrorSummary, FormField, InlineMessage, LaborRoleSelect, MoneyInput, MoneyPipe, ReactiveFormsModule, TextareaField],
  templateUrl: './rate-card-form.html',
  styleUrl: './rate-card-form.scss',
})
export class RateCardForm implements OnChanges {
  @Input() rate: RateCardRateDto | null = null;
  @Input() saving = false;
  @Input() apiErrors: readonly string[] = [];

  @Output() readonly submitted = new EventEmitter<RateCardUpsertRequest>();
  @Output() readonly cancelled = new EventEmitter<void>();

  protected readonly form = new FormGroup({
    laborRoleId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    hourlyRate: new FormControl<number | null>(null, {
      validators: [Validators.required, Validators.min(0.01)],
    }),
    currency: new FormControl('BRL', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(3), Validators.maxLength(3)],
    }),
    validFrom: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    validTo: new FormControl('', { nonNullable: true }),
    notes: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(2000)] }),
  });

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['rate'] && this.rate) {
      this.form.patchValue({
        laborRoleId: this.rate.laborRoleId,
        hourlyRate: this.rate.hourlyRate,
        currency: this.rate.currency ?? 'BRL',
        validFrom: toDateInput(this.rate.validFrom),
        validTo: this.rate.validTo ? toDateInput(this.rate.validTo) : '',
        notes: this.rate.notes ?? '',
      });
    }
  }

  protected roleChanged(roleId: string): void {
    this.form.controls.laborRoleId.setValue(roleId);
    this.form.controls.laborRoleId.markAsDirty();
  }

  protected submit(): void {
    if (this.form.invalid || this.invalidPeriod()) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.submitted.emit({
      laborRoleId: raw.laborRoleId,
      hourlyRate: Number(raw.hourlyRate),
      currency: raw.currency.trim().toUpperCase() || 'BRL',
      validFrom: raw.validFrom,
      validTo: raw.validTo || null,
      notes: raw.notes.trim() || null,
    });
  }

  protected invalidPeriod(): boolean {
    const { validFrom, validTo } = this.form.getRawValue();
    return Boolean(validFrom && validTo && validTo < validFrom);
  }

  protected fieldError(name: keyof typeof this.form.controls): string | null {
    const control = this.form.controls[name];
    if (!control.touched && !control.dirty) return null;
    if (control.hasError('required')) return 'Campo obrigatório.';
    if (control.hasError('min')) return 'Informe um valor maior que zero.';
    if (control.hasError('maxlength') || control.hasError('minlength')) return 'Valor inválido.';
    return control.invalid ? 'Valor inválido.' : null;
  }
}

function toDateInput(value: string): string {
  return value.slice(0, 10);
}
