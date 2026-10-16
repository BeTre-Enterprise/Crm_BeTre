import { Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { catchError, debounceTime, distinctUntilChanged, finalize, map, of, switchMap } from 'rxjs';

import type { DuplicateCandidatesResponse } from '@core/api/generated';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { DuplicateAlert } from '@shared/dedupe/components/duplicate-alert/duplicate-alert';
import {
  DUPLICATE_PREFLIGHT_DEBOUNCE_MS,
  DuplicatePreflightService,
} from '@shared/dedupe/services/duplicate-preflight.service';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextField } from '@shared/ui/forms/text-field/text-field';

import { CompanySelect } from '@features/companies/components/company-select/company-select';
import {
  createContactForm,
  toContactDuplicateQuery,
  toContactRequest,
} from '@features/contacts/forms/contact-form';
import { ContactsService } from '@features/contacts/services/contacts.service';

import type { QuickCreateContext } from '../quick-create.service';
import type { QuickCreated } from './quick-created';

/**
 * Contato em quatro campos, com a empresa já respondida quando a origem sabe qual é.
 *
 * Quem está na página de uma empresa e pede "novo contato" já respondeu "de qual empresa". A
 * gaveta esconde o seletor nesse caso: um campo pré-preenchido e destravado convida a trocar
 * a empresa sem querer, e o contato nasce pendurado no lugar errado.
 */
@Component({
  selector: 'app-contact-quick-form',
  imports: [CompanySelect, DuplicateAlert, FormErrorSummary, ReactiveFormsModule, TextField],
  templateUrl: './contact-quick-form.html',
})
export class ContactQuickForm {
  private readonly contacts = inject(ContactsService);
  private readonly preflight = inject(DuplicatePreflightService);
  private readonly errorMapper = inject(FormErrorMapper);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly context = input<QuickCreateContext>({});
  readonly created = output<QuickCreated>();

  protected readonly form = createContactForm();
  protected readonly saving = signal(false);
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly duplicates = signal<DuplicateCandidatesResponse | null>(null);

  constructor() {
    // `effect`, e não uma leitura no construtor: uma entrada de sinal ainda vale o padrão
    // quando o construtor roda, e o pré-preenchimento simplesmente não acontecia.
    effect(() => {
      const companyId = this.context().companyId;
      if (companyId) this.form.controls.companyId.setValue(companyId, { emitEvent: false });
    });

    this.form.valueChanges
      .pipe(
        debounceTime(DUPLICATE_PREFLIGHT_DEBOUNCE_MS),
        map(() => toContactDuplicateQuery(this.form.getRawValue())),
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

          return this.preflight.contact(request);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.duplicates.set(result));
  }

  protected get companyIsFixed(): boolean {
    return Boolean(this.context().companyId);
  }

  protected get companyName(): string {
    return this.context().companyName ?? 'a empresa desta tela';
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(['Informe a empresa e o nome do contato.']);
      return;
    }

    this.saving.set(true);
    this.formErrors.set([]);

    this.contacts
      .create(toContactRequest(this.form.getRawValue()))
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
        if (!contact?.id) return;
        this.toasts.success('Contato criado', contact.name ?? 'Cadastro concluído.');
        this.created.emit({ label: contact.name ?? 'Contato', url: `/app/contacts/${contact.id}` });
      });
  }
}
