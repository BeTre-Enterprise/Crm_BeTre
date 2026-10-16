import { Component, EventEmitter, Output, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextField } from '@shared/ui/forms/text-field/text-field';

import { LGPD_SCOPE_OPTIONS, type LgpdAnonymizePayload } from '../../models/lgpd.models';

@Component({
  selector: 'app-lgpd-anonymize-form',
  imports: [FormErrorSummary, ReactiveFormsModule, TextField],
  templateUrl: './lgpd-anonymize-form.html',
  styleUrl: './lgpd-anonymize-form.scss',
})
export class LgpdAnonymizeForm {
  private readonly fb = inject(FormBuilder);

  @Output() readonly submitted = new EventEmitter<LgpdAnonymizePayload>();

  protected readonly scopeOptions = LGPD_SCOPE_OPTIONS;
  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    reason: ['', [Validators.required, Validators.minLength(10)]],
    leads: [true],
    contacts: [true],
    activities: [false],
    acknowledged: [false, [Validators.requiredTrue]],
    confirmation: ['', [Validators.required, Validators.pattern(/^ANONIMIZAR$/)]],
  });

  protected get errors(): readonly string[] {
    if (!this.form.touched && !this.form.dirty) return [];

    const errors: string[] = [];
    const value = this.form.getRawValue();

    if (this.form.controls.email.errors?.['required']) errors.push('Informe o e-mail do titular.');
    if (this.form.controls.email.errors?.['email']) errors.push('Informe um e-mail válido.');
    if (this.form.controls.reason.errors?.['required'])
      errors.push('Informe o motivo da anonimização.');
    if (this.form.controls.reason.errors?.['minlength']) {
      errors.push('O motivo precisa ter pelo menos 10 caracteres.');
    }
    if (!value.leads && !value.contacts && !value.activities) {
      errors.push('Selecione ao menos um escopo para anonimizar.');
    }
    if (!value.acknowledged) errors.push('Confirme que entende o impacto da anonimização.');
    if (value.confirmation !== 'ANONIMIZAR') errors.push('Digite ANONIMIZAR para confirmar.');

    return errors;
  }

  protected submit(): void {
    this.form.markAllAsTouched();
    const value = this.form.getRawValue();

    if (this.form.invalid || (!value.leads && !value.contacts && !value.activities)) {
      return;
    }

    this.submitted.emit({
      email: value.email.trim(),
      reason: value.reason.trim(),
      scope: {
        leads: value.leads,
        contacts: value.contacts,
        activities: value.activities,
      },
    });
  }
}
