import { Component, EventEmitter, Output, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-lgpd-export-form',
  imports: [FormErrorSummary, ReactiveFormsModule, TextField],
  templateUrl: './lgpd-export-form.html',
  styleUrl: './lgpd-export-form.scss',
})
export class LgpdExportForm {
  private readonly fb = inject(FormBuilder);

  @Output() readonly submitted = new EventEmitter<string>();

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
  });

  protected get errors(): readonly string[] {
    const email = this.form.controls.email;
    if (!email.touched || email.valid) return [];
    if (email.errors?.['required']) return ['Informe o e-mail do titular.'];
    if (email.errors?.['email']) return ['Informe um e-mail valido.'];
    return [];
  }

  protected submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    this.submitted.emit(this.form.getRawValue().email.trim());
  }
}
