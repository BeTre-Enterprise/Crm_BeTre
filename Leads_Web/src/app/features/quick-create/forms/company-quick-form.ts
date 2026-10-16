import { Component, inject, output, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DestroyRef } from '@angular/core';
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
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { formatCnpj } from '@shared/utils/br-input-utils';

import {
  createCompanyForm,
  toCompanyDuplicateQuery,
  toCompanyRequest,
} from '@features/companies/forms/company-form';
import { CompaniesService } from '@features/companies/services/companies.service';

import type { QuickCreated } from './quick-created';

/**
 * Empresa em três campos.
 *
 * Nome, CNPJ e responsável — o resto (site, setor, porte, notas) continua na página completa,
 * porque quem está no meio de outra coisa não vai preencher oito campos. O formulário é o
 * mesmo objeto da página: os campos que a gaveta não desenha ficam vazios, exatamente como
 * ficariam se a pessoa os pulasse lá.
 *
 * O preflight de duplicidade vem junto. Sem ele, a gaveta seria a porta mais rápida para
 * criar a segunda "ONIUM Engenharia" — e a facilidade viraria o problema.
 */
@Component({
  selector: 'app-company-quick-form',
  imports: [DuplicateAlert, FormErrorSummary, OwnerSelect, ReactiveFormsModule, TextField],
  templateUrl: './company-quick-form.html',
})
export class CompanyQuickForm {
  private readonly companies = inject(CompaniesService);
  private readonly preflight = inject(DuplicatePreflightService);
  private readonly errorMapper = inject(FormErrorMapper);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly created = output<QuickCreated>();

  protected readonly form = createCompanyForm();
  protected readonly saving = signal(false);
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly duplicates = signal<DuplicateCandidatesResponse | null>(null);

  constructor() {
    this.form.valueChanges
      .pipe(
        debounceTime(DUPLICATE_PREFLIGHT_DEBOUNCE_MS),
        map(() => toCompanyDuplicateQuery(this.form.getRawValue())),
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

          return this.preflight.company(request);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.duplicates.set(result));

    this.form.controls.cnpj.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => {
        const formatted = formatCnpj(value ?? '');
        if (formatted !== value) {
          this.form.controls.cnpj.setValue(formatted, { emitEvent: false });
        }
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(['Informe o nome da empresa e revise os campos destacados.']);
      return;
    }

    this.saving.set(true);
    this.formErrors.set([]);

    this.companies
      .create(toCompanyRequest(this.form.getRawValue()))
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
        if (!company?.id) return;
        this.toasts.success('Empresa criada', company.name ?? 'Cadastro concluído.');
        this.created.emit({
          label: company.name ?? 'Empresa',
          url: `/app/companies/${company.id}`,
        });
      });
  }
}
