import type { DuplicateCandidatesResponse } from '@core/api/generated';
import { DuplicateAlert } from '@shared/dedupe/components/duplicate-alert/duplicate-alert';
import {
  DUPLICATE_PREFLIGHT_DEBOUNCE_MS,
  DuplicatePreflightService,
} from '@shared/dedupe/services/duplicate-preflight.service';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, finalize, map, of, switchMap } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { brazilianPhoneValidator, formatBrazilianPhone } from '@shared/utils/br-input-utils';

import { leadFormDefaults } from '../../models/leads.models';
import { LeadsService } from '../../services/leads.service';

@Component({
  selector: 'app-lead-form-page',
  imports: [
    DuplicateAlert,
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
  templateUrl: './lead-form.html',
  styleUrl: './lead-form.scss',
})
export class LeadFormPage {
  private readonly leads = inject(LeadsService);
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

  protected readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    phone: new FormControl('', { nonNullable: true, validators: [brazilianPhoneValidator] }),
    company: new FormControl('', { nonNullable: true }),
    service: new FormControl('', { nonNullable: true }),
    subject: new FormControl('', { nonNullable: true }),
    message: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    source: new FormControl('Internal', { nonNullable: true }),
    lang: new FormControl('pt-BR', { nonNullable: true }),
    utmSource: new FormControl('', { nonNullable: true }),
    utmMedium: new FormControl('', { nonNullable: true }),
    utmCampaign: new FormControl('', { nonNullable: true }),
    utmTerm: new FormControl('', { nonNullable: true }),
    utmContent: new FormControl('', { nonNullable: true }),
    pagePath: new FormControl('', { nonNullable: true }),
    pageReferrer: new FormControl('', { nonNullable: true }),
    ownerUserId: new FormControl('', { nonNullable: true }),
    consentAccepted: new FormControl(true, { nonNullable: true }),
    consentVersion: new FormControl('internal-ui', { nonNullable: true }),
  });

  constructor() {
    // Preflight com debounce e sinal mínimo: sem isso seriam consultas por tecla, todas
    // incapazes de encontrar qualquer coisa útil.
    this.form.valueChanges
      .pipe(
        debounceTime(DUPLICATE_PREFLIGHT_DEBOUNCE_MS),
        map(() => this.form.getRawValue()),
        map((value) => ({
          name: value.name.trim() || undefined,
          email: value.email.trim() || undefined,
          phone: value.phone.trim() || undefined,
          company: value.company.trim() || undefined,
          excludeId: this.id ?? undefined,
        })),
        distinctUntilChanged((a, b) => JSON.stringify(a) === JSON.stringify(b)),
        switchMap((request) => {
          if (
            !DuplicatePreflightService.hasEnoughSignal([
              request.name,
              request.email,
              request.phone,
              request.company,
            ])
          ) {
            this.duplicates.set(null);
            return of(null);
          }

          this.checkingDuplicates.set(true);
          return this.preflight
            .lead(request)
            .pipe(finalize(() => this.checkingDuplicates.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.duplicates.set(result));

    // A máscara de telefone era um handler no template. Com o campo vindo do Design
    // System, ela passa a viver no formulário: o valor continua sendo formatado enquanto
    // o usuário digita, sem que o controle conheça regra brasileira.
    this.form.controls.phone.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => {
        const formatted = formatBrazilianPhone(value ?? '');
        if (formatted !== value) {
          this.form.controls.phone.setValue(formatted, { emitEvent: false });
        }
      });

    if (this.id) {
      this.leads
        .getById(this.id, true)
        .pipe(
          catchError(() => {
            this.errorMessage.set('Não foi possível carregar o lead.');
            return of(null);
          }),
          finalize(() => this.loading.set(false)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((lead) => {
          if (lead) {
            this.form.patchValue({
              name: lead.name ?? '',
              email: lead.email ?? '',
              phone: formatBrazilianPhone(lead.phone ?? ''),
              company: lead.company ?? '',
              service: lead.service ?? '',
              subject: lead.subject ?? '',
              message: lead.message ?? '',
              source: lead.source ?? 'Internal',
              lang: lead.lang ?? 'pt-BR',
              utmSource: lead.utmSource ?? '',
              utmMedium: lead.utmMedium ?? '',
              utmCampaign: lead.utmCampaign ?? '',
              utmTerm: lead.utmTerm ?? '',
              utmContent: lead.utmContent ?? '',
              pagePath: lead.pagePath ?? '',
              pageReferrer: lead.pageReferrer ?? '',
              ownerUserId: lead.ownerUserId ?? '',
              consentAccepted: lead.consentAccepted ?? true,
              consentVersion: lead.consentVersion ?? 'internal-ui',
            });
          }
        });
    } else {
      const defaults = leadFormDefaults();
      this.form.patchValue({
        name: defaults.name,
        email: defaults.email,
        message: defaults.message,
        consentAccepted: defaults.consentAccepted,
        consentVersion: defaults.consentVersion ?? 'internal-ui',
        source: defaults.source ?? 'Internal',
        lang: defaults.lang ?? 'pt-BR',
        utmSource: '',
        utmMedium: '',
        utmCampaign: '',
        utmTerm: '',
        utmContent: '',
        pagePath: '',
        pageReferrer: '',
        phone: '',
        company: '',
        service: '',
        subject: '',
        ownerUserId: this.auth.can('users.read') ? '' : (this.auth.user()?.id ?? ''),
      });
    }
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set([
        'Preencha nome, e-mail válido, telefone válido e mensagem antes de salvar.',
      ]);
      return;
    }

    this.saving.set(true);
    this.formErrors.set([]);
    const value = this.form.getRawValue();
    const request = {
      ...value,
      ownerUserId: value.ownerUserId || null,
      company: value.company || null,
      phone: value.phone || null,
      service: value.service || null,
      subject: value.subject || null,
      source: value.source || null,
      lang: value.lang || null,
      utmSource: value.utmSource || null,
      utmMedium: value.utmMedium || null,
      utmCampaign: value.utmCampaign || null,
      utmTerm: value.utmTerm || null,
      utmContent: value.utmContent || null,
      pagePath: value.pagePath || null,
      pageReferrer: value.pageReferrer || null,
    };
    const save$ = this.id ? this.leads.update(this.id, request) : this.leads.create(request);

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
      .subscribe((lead) => {
        if (lead?.id) {
          this.toasts.success('Lead salvo', 'O lead administrativo foi salvo com sucesso.');
          void this.router.navigate(['/app/leads', lead.id]);
        }
      });
  }
}
