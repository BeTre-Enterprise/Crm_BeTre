import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, of } from 'rxjs';

import type { LeadCreateRequest, LeadCreateResponse } from '@core/api/generated';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { normalizeApiError } from '@core/errors/api-error-normalizer';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { environment } from '../../../../../environments/environment';

import { PublicLeadService } from '../../services/public-lead.service';

@Component({
  selector: 'app-public-lead-test-page',
  imports: [FormErrorSummary, ReactiveFormsModule],
  templateUrl: './public-lead-test.html',
  styleUrl: './public-lead-test.scss',
})
export class PublicLeadTestPage {
  private readonly publicLead = inject(PublicLeadService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly formErrors = inject(FormErrorMapper);

  protected readonly officialSiteUrl = environment.publicLeadCapture.officialSiteUrl;
  protected readonly captchaSiteKey = environment.publicLeadCapture.captchaSiteKey;
  protected readonly loading = signal(false);
  protected readonly submitted = signal<LeadCreateResponse | null>(null);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    phone: new FormControl('', { nonNullable: true }),
    company: new FormControl('', { nonNullable: true }),
    service: new FormControl('', { nonNullable: true }),
    subject: new FormControl('', { nonNullable: true }),
    message: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(10)],
    }),
    captchaToken: new FormControl<string>(environment.publicLeadCapture.testCaptchaToken, {
      nonNullable: true,
      validators: [Validators.required],
    }),
    consentAccepted: new FormControl(true, {
      nonNullable: true,
      validators: [Validators.requiredTrue],
    }),
    source: new FormControl('lead-test-helper', { nonNullable: true }),
    path: new FormControl('/public/lead-test', { nonNullable: true }),
    referrer: new FormControl('', { nonNullable: true }),
    userAgent: new FormControl(navigator.userAgent, { nonNullable: true }),
  });

  protected apiError(controlName: string): string | null {
    return this.formErrors.getApiError(this.form.get(controlName));
  }

  protected submit(): void {
    this.submitted.set(null);
    this.errors.set([]);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errors.set(['Revise os campos obrigatorios antes de enviar.']);
      return;
    }

    this.loading.set(true);

    this.publicLead
      .createLead(this.toPayload())
      .pipe(
        catchError((error: unknown) => {
          const formMessage = this.formErrors.applyApiError(this.form, error);
          this.errors.set([formMessage ?? this.statusMessage(error)]);
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => {
        if (!response) return;
        this.submitted.set(response);
        this.form.markAsPristine();
      });
  }

  private toPayload(): LeadCreateRequest {
    const value = this.form.getRawValue();

    return {
      name: value.name,
      email: value.email,
      phone: emptyToNull(value.phone),
      company: emptyToNull(value.company),
      service: emptyToNull(value.service),
      subject: emptyToNull(value.subject),
      message: value.message,
      captchaToken: value.captchaToken,
      consentAccepted: value.consentAccepted,
      consentVersion: environment.publicLeadCapture.consentVersion,
      source: value.source,
      page: {
        path: value.path,
        referrer: emptyToNull(value.referrer),
      },
      client: {
        userAgent: emptyToNull(value.userAgent),
      },
      lang: navigator.language,
    };
  }

  private statusMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const normalized = normalizeApiError(error);
      if (normalized.status === 415) {
        return 'A API rejeitou o formato da requisicao. Verifique se o site esta enviando JSON.';
      }
      if (normalized.status === 400) {
        return 'A API rejeitou o payload. Revise os campos e o captchaToken.';
      }
      return normalized.message;
    }

    return 'Não foi possível enviar o lead de teste.';
  }
}

function emptyToNull(value: string): string | null {
  const normalized = value.trim();
  return normalized ? normalized : null;
}
