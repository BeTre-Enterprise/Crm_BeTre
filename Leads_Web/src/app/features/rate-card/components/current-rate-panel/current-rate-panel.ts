import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { catchError, finalize, of } from 'rxjs';

import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { MoneyValue } from '@shared/ui/value/money-value';

import { LaborRoleSelect } from '../labor-role-select/labor-role-select';
import type { RateCardRateDto } from '../../models/rate-card.models';
import { RateCardService } from '../../services/rate-card.service';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

@Component({
  selector: 'app-current-rate-panel',
  imports: [DateField, DateValuePipe, LaborRoleSelect, MoneyValue, ReactiveFormsModule, TextField],
  templateUrl: './current-rate-panel.html',
  styleUrl: './current-rate-panel.scss',
})
export class CurrentRatePanel {
  private readonly rateCard = inject(RateCardService);

  protected readonly loading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly currentRate = signal<RateCardRateDto | null>(null);

  protected readonly form = new FormGroup({
    laborRoleId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    referenceDate: new FormControl(todayInput(), {
      nonNullable: true,
      validators: [Validators.required],
    }),
    currency: new FormControl('BRL', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(3)],
    }),
  });

  protected roleChanged(roleId: string): void {
    this.form.controls.laborRoleId.setValue(roleId);
    this.form.controls.laborRoleId.markAsDirty();
  }

  protected search(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.loading.set(true);
    this.errorMessage.set('');
    this.currentRate.set(null);
    this.rateCard
      .getCurrentRate(raw.laborRoleId, raw.referenceDate, raw.currency.trim().toUpperCase())
      .pipe(
        catchError((error: unknown) => {
          if (error instanceof HttpErrorResponse && error.status === 404) {
            this.errorMessage.set(
              'Nenhum preço vigente encontrado para o papel e data informados.',
            );
          } else {
            this.errorMessage.set('Não foi possível consultar o preço vigente.');
          }
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
      )
      .subscribe((rate) => this.currentRate.set(rate));
  }
}

function todayInput(): string {
  return new Date().toISOString().slice(0, 10);
}
