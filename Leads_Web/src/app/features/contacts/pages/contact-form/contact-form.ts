import type { DuplicateCandidatesResponse } from '@core/api/generated';
import { DuplicateAlert } from '@shared/dedupe/components/duplicate-alert/duplicate-alert';
import {
  DUPLICATE_PREFLIGHT_DEBOUNCE_MS,
  DuplicatePreflightService,
} from '@shared/dedupe/services/duplicate-preflight.service';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, finalize, map, of, switchMap } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { CompanySelect } from '@features/companies/components/company-select/company-select';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { CheckboxField } from '@shared/ui/forms/checkbox-field/checkbox-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { formatBrazilianPhone } from '@shared/utils/br-input-utils';

import {
  createContactForm,
  toContactDuplicateQuery,
  toContactRequest,
} from '../../forms/contact-form';
import { ContactsService } from '../../services/contacts.service';

@Component({
  selector: 'app-contact-form-page',
  imports: [
    DuplicateAlert,
    CheckboxField,
    CompanySelect,
    ErrorState,
    FormErrorSummary,
    LoadingState,
    OwnerSelect,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    TextField,
    TextareaField,
  ],
  templateUrl: './contact-form.html',
  styleUrl: './contact-form.scss',
})
export class ContactFormPage {
  private readonly contacts = inject(ContactsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly preflight = inject(DuplicatePreflightService);
  private readonly toasts = inject(ToastService);
  private readonly errorMapper = inject(FormErrorMapper);
  private readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly isEdit = this.id !== null;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly duplicates = signal<DuplicateCandidatesResponse | null>(null);
  protected readonly checkingDuplicates = signal(false);

  protected readonly form = createContactForm();

  constructor() {
    // Preflight com debounce e sinal mínimo: sem isso seriam consultas por tecla, todas
    // incapazes de encontrar qualquer coisa útil.
    this.form.valueChanges
      .pipe(
        debounceTime(DUPLICATE_PREFLIGHT_DEBOUNCE_MS),
        map(() => this.form.getRawValue()),
        map((value) => toContactDuplicateQuery(value, this.id ?? undefined)),
        distinctUntilChanged((a, b) => JSON.stringify(a) === JSON.stringify(b)),
        switchMap((request) => {
          if (
            !request.companyId ||
            !DuplicatePreflightService.hasEnoughSignal([
              request.name,
              request.email,
              request.phone,
              request.whatsApp,
            ])
          ) {
            this.duplicates.set(null);
            return of(null);
          }

          this.checkingDuplicates.set(true);
          return this.preflight
            .contact(request)
            .pipe(finalize(() => this.checkingDuplicates.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.duplicates.set(result));

    // As máscaras de telefone eram aplicadas por handlers no template. Com os campos
    // vindos do Design System, elas passam a viver no formulário: o valor continua sendo
    // formatado enquanto o usuário digita, sem que o controle conheça regra brasileira.
    for (const controlName of ['phone', 'whatsApp'] as const) {
      const control = this.form.controls[controlName];
      control.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((value) => {
        const formatted = formatBrazilianPhone(value ?? '');
        if (formatted !== value) control.setValue(formatted, { emitEvent: false });
      });
    }

    if (!this.id) {
      this.form.patchValue({
        companyId: this.route.snapshot.queryParamMap.get('companyId') ?? '',
        ownerUserId: this.auth.can('users.read') ? '' : (this.auth.user()?.id ?? ''),
      });
      return;
    }

    this.contacts
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o contato.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((contact) => {
        if (contact) {
          this.form.patchValue({
            companyId: contact.companyId ?? '',
            name: contact.name ?? '',
            email: contact.email ?? '',
            additionalEmails: (contact.additionalEmails ?? []).join(', '),
            phone: formatBrazilianPhone(contact.phone ?? ''),
            whatsApp: formatBrazilianPhone(contact.whatsApp ?? ''),
            title: contact.title ?? '',
            isPrimary: contact.isPrimary ?? false,
            notes: contact.notes ?? '',
            ownerUserId: contact.ownerUserId ?? '',
            rowVersion: contact.rowVersion ?? '',
          });
        }
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(this.localSummaryErrors());
      return;
    }

    const value = this.form.getRawValue();
    const request = toContactRequest(value);

    this.saving.set(true);
    this.formErrors.set([]);
    const save$ = this.id ? this.contacts.update(this.id, request) : this.contacts.create(request);

    save$
      .pipe(
        catchError((error: unknown) => {
          const general = this.errorMapper.applyApiError(this.form, error);
          this.formErrors.set([general || 'Revise os campos destacados.']);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((contact) => {
        if (contact?.id) {
          this.toasts.success('Contato salvo', 'O contato comercial foi salvo com sucesso.');
          void this.router.navigate(['/app/contacts', contact.id]);
        }
      });
  }

  private localSummaryErrors(): readonly string[] {
    const errors: string[] = [];

    if (this.form.controls.companyId.invalid) {
      errors.push('Selecione a company vinculada ao contato.');
    }

    if (this.form.controls.name.invalid) {
      errors.push('Informe o nome do contato.');
    }

    if (this.form.controls.email.invalid) {
      errors.push('Revise o e-mail informado.');
    }

    if (this.form.controls.phone.invalid || this.form.controls.whatsApp.invalid) {
      errors.push('Revise os telefones informados.');
    }

    return errors.length ? errors : ['Revise os campos destacados.'];
  }

  private localError(control: AbstractControl, messages: Record<string, string>): string | null {
    const key = Object.keys(messages).find((errorKey) => control.hasError(errorKey));
    return key ? messages[key] : null;
  }
}
