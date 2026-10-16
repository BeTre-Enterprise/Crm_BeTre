import type { DuplicateCandidatesResponse } from '@core/api/generated';
import { DuplicateAlert } from '@shared/dedupe/components/duplicate-alert/duplicate-alert';
import {
  DUPLICATE_PREFLIGHT_DEBOUNCE_MS,
  DuplicatePreflightService,
} from '@shared/dedupe/services/duplicate-preflight.service';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, finalize, map, of, switchMap } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { formatCnpj } from '@shared/utils/br-input-utils';

import {
  createCompanyForm,
  toCompanyDuplicateQuery,
  toCompanyRequest,
} from '../../forms/company-form';
import { CompaniesService } from '../../services/companies.service';

@Component({
  selector: 'app-company-form-page',
  imports: [
    DuplicateAlert,
    ErrorState,
    FormErrorSummary,
    LoadingState,
    OwnerSelect,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    TextField,
    TextareaField,
  ],
  templateUrl: './company-form.html',
  styleUrl: './company-form.scss',
})
export class CompanyFormPage {
  private readonly companies = inject(CompaniesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly errorMapper = inject(FormErrorMapper);
  private readonly auth = inject(AuthService);
  private readonly preflight = inject(DuplicatePreflightService);

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly isEdit = this.id !== null;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly duplicates = signal<DuplicateCandidatesResponse | null>(null);
  protected readonly checkingDuplicates = signal(false);
  protected readonly industryOptions = [
    'Agronegócio',
    'Construção',
    'Educação',
    'Energia',
    'Financeiro',
    'Governo',
    'Indústria',
    'Logística',
    'Saúde',
    'Serviços',
    'Tecnologia',
    'Varejo',
  ];
  protected readonly sizeRangeOptions = [
    'MEI / Autônomo',
    '1-10 funcionários',
    '11-50 funcionários',
    '51-200 funcionários',
    '201-500 funcionários',
    '501-1000 funcionários',
    '1000+ funcionários',
  ];

  protected readonly form = createCompanyForm();

  constructor() {
    // Preflight de duplicidade enquanto a pessoa digita, com debounce e sinal mínimo: sem
    // isso seriam três consultas por tecla, todas incapazes de encontrar qualquer coisa.
    //
    // `distinctUntilChanged` sobre o payload serializado evita repetir a mesma consulta
    // quando o usuário corrige e desfaz, ou navega entre campos sem mudar nada.
    this.form.valueChanges
      .pipe(
        debounceTime(DUPLICATE_PREFLIGHT_DEBOUNCE_MS),
        map(() => this.form.getRawValue()),
        map((value) => toCompanyDuplicateQuery(value, this.id ?? undefined)),
        distinctUntilChanged((a, b) => JSON.stringify(a) === JSON.stringify(b)),
        switchMap((request) => {
          if (
            !DuplicatePreflightService.hasEnoughSignal([
              request.cnpj,
              request.name,
              request.tradeName,
              request.website,
            ])
          ) {
            this.duplicates.set(null);
            return of(null);
          }

          this.checkingDuplicates.set(true);
          return this.preflight
            .company(request)
            .pipe(finalize(() => this.checkingDuplicates.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.duplicates.set(result));

    // A máscara de CNPJ era aplicada por um handler no template. Com o campo vindo do
    // Design System, ela passa a viver no formulário: o valor continua sendo formatado
    // enquanto o usuário digita, sem que o controle precise conhecer regra brasileira.
    this.form.controls.cnpj.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => {
        const formatted = formatCnpj(value ?? '');
        if (formatted !== value) {
          this.form.controls.cnpj.setValue(formatted, { emitEvent: false });
        }
      });

    if (!this.id) {
      this.form.patchValue({
        ownerUserId: this.auth.can('users.read') ? '' : (this.auth.user()?.id ?? ''),
      });
      return;
    }

    this.companies
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a empresa.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((company) => {
        if (company) {
          this.form.patchValue({
            name: company.name ?? '',
            tradeName: company.tradeName ?? '',
            cnpj: formatCnpj(company.cnpj ?? ''),
            website: company.website ?? '',
            industry: company.industry ?? '',
            sizeRange: company.sizeRange ?? '',
            notes: company.notes ?? '',
            ownerUserId: company.ownerUserId ?? '',
            rowVersion: company.rowVersion ?? '',
          });
        }
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(['Informe o nome da empresa e revise os campos destacados.']);
      return;
    }

    const request = toCompanyRequest(this.form.getRawValue());

    this.saving.set(true);
    this.formErrors.set([]);
    const save$ = this.id
      ? this.companies.update(this.id, request)
      : this.companies.create(request);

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
      .subscribe((company) => {
        if (company?.id) {
          this.toasts.success('Empresa salva', 'A conta comercial foi salva com sucesso.');
          void this.router.navigate(['/app/companies', company.id]);
        }
      });
  }

  protected industryChoices(): readonly SelectOption[] {
    return toOptions(this.industryOptions);
  }

  protected sizeRangeChoices(): readonly SelectOption[] {
    return toOptions(this.sizeRangeOptions);
  }
}

/**
 * O `SelectField` preserva sozinho um valor que não está mais na lista (indústria ou
 * porte descontinuado), então o formulário não precisa mais injetar a opção atual.
 */
function toOptions(values: readonly string[]): readonly SelectOption[] {
  return values.map((value) => ({ value, label: value }));
}
