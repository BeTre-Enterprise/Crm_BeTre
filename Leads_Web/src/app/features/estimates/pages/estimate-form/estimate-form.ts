import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, forkJoin, map, of, switchMap } from 'rxjs';

import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { OpportunitySelect } from '@features/opportunities/components/opportunity-select/opportunity-select';
import { RateCardService } from '@features/rate-card/services/rate-card.service';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { CurrencySelect } from '@shared/ui/currency-select/currency-select';
import { MoneyInput } from '@shared/ui/money-input/money-input';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { EstimateLinesEditor } from '../../components/estimate-lines-editor/estimate-lines-editor';
import { EstimateTextListEditor } from '../../components/estimate-text-list-editor/estimate-text-list-editor';
import { PricingSummary } from '../../components/pricing-summary/pricing-summary';
import type {
  EstimateDetailsDto,
  EstimateLineRequest,
  EstimateUpsertRequest,
  LaborRoleDto,
} from '../../models/estimates.models';
import { EstimatesService } from '../../services/estimates.service';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

type LineGroup = FormGroup<{
  laborRoleId: FormControl<string>;
  description: FormControl<string>;
  hours: FormControl<number | null>;
}>;

interface MissingRate {
  laborRoleId: string;
  label: string;
}

@Component({
  selector: 'app-estimate-form-page',
  imports: [CurrencySelect, DateField, ErrorState, EstimateLinesEditor, EstimateTextListEditor, FormErrorSummary, FormField, LoadingState, MoneyInput, OpportunitySelect, PageHeader, PricingSummary, ReactiveFormsModule, RouterLink, TextField, TextareaField],
  templateUrl: './estimate-form.html',
  styleUrl: './estimate-form.scss',
})
export class EstimateFormPage {
  private readonly estimates = inject(EstimatesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly errorMapper = inject(FormErrorMapper);
  private readonly rateCard = inject(RateCardService);

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly isEdit = this.id !== null;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly rateCardMessage = signal('');
  protected readonly estimate = signal<EstimateDetailsDto | null>(null);
  protected readonly laborRoles = signal<readonly LaborRoleDto[]>([]);

  protected readonly form = new FormGroup({
    opportunityId: new FormControl(this.route.snapshot.queryParamMap.get('opportunityId') ?? '', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    validUntil: new FormControl('', { nonNullable: true }),
    notes: new FormControl('', { nonNullable: true }),
    currency: new FormControl('BRL', { nonNullable: true, validators: [Validators.required] }),
    markupPercent: new FormControl<number | null>(0, [Validators.min(0), Validators.max(1000)]),
    discountAmount: new FormControl<number | null>(0, [Validators.min(0)]),
    adjustmentAmount: new FormControl<number | null>(0),
    rowVersion: new FormControl<string | number[] | null>(null),
    lines: new FormArray<LineGroup>([]),
    assumptions: new FormArray<FormControl<string>>([]),
    outOfScope: new FormArray<FormControl<string>>([]),
  });

  protected get lines(): FormArray<LineGroup> {
    return this.form.controls.lines;
  }

  protected get assumptions(): FormArray<FormControl<string>> {
    return this.form.controls.assumptions;
  }

  protected get outOfScope(): FormArray<FormControl<string>> {
    return this.form.controls.outOfScope;
  }

  constructor() {
    this.estimates
      .laborRoles()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((page) => this.laborRoles.set(page.items ?? []));

    if (!this.isEdit) {
      this.lines.push(this.createLine());
      this.assumptions.push(new FormControl('', { nonNullable: true }));
      this.loading.set(false);
      return;
    }

    this.estimates
      .getById(this.id ?? '')
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a estimativa.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((estimate) => {
        if (!estimate) return;
        this.estimate.set(estimate);
        this.patch(estimate);
        if (estimate.status === 'Approved') {
          this.form.disable();
        }
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(['Informe oportunidade, moeda e linhas válidas.']);
      return;
    }

    const raw = this.form.getRawValue();
    const body: EstimateUpsertRequest = {
      validUntil: raw.validUntil || null,
      notes: raw.notes || null,
      currency: raw.currency || 'BRL',
      // Pontos percentuais dos dois lados: o campo diz "%", a API guarda "%".
      //
      // Havia uma conversão que adivinhava a unidade pelo valor (`> 1 ? /100 : identidade`).
      // Quem digitasse 20 querendo vinte por cento mandava 0,2 — e a estimativa saía com um
      // centésimo da margem pretendida, sem nenhum aviso. A unidade não é algo a deduzir do
      // número; ela está no contrato.
      markupPercent: raw.markupPercent ?? 0,
      discountAmount: raw.discountAmount ?? 0,
      adjustmentAmount: raw.adjustmentAmount ?? 0,
      rowVersion: raw.rowVersion || null,
      lines: raw.lines
        .filter((line) => line.laborRoleId && Number(line.hours) > 0)
        .map(
          (line): EstimateLineRequest => ({
            laborRoleId: line.laborRoleId,
            description: line.description || null,
            hours: Number(line.hours ?? 0),
          }),
        ),
      assumptions: raw.assumptions.map((item) => item.trim()).filter(Boolean),
      outOfScope: raw.outOfScope.map((item) => item.trim()).filter(Boolean),
    };

    if (!body.lines?.length) {
      this.formErrors.set([
        'Adicione ao menos uma linha com papel e horas para salvar a estimativa.',
      ]);
      return;
    }

    this.saving.set(true);
    this.formErrors.set([]);
    this.rateCardMessage.set('');

    this.validateCurrentRates(body.lines, body.currency || 'BRL')
      .pipe(
        switchMap((missingRates) => {
          if (missingRates.length) {
            const message = this.buildMissingRateMessage(missingRates);
            this.formErrors.set([message]);
            this.rateCardMessage.set(message);
            this.toasts.error('Preço vigente obrigatório', message);
            return of(null);
          }

          const request$ = this.isEdit
            ? this.estimates.update(this.id ?? '', body)
            : this.estimates.create(raw.opportunityId, body);

          return request$;
        }),
        catchError((error: unknown) => {
          const general = this.toEstimateErrorMessage(
            this.errorMapper.applyApiError(this.form, error),
          );
          this.formErrors.set([
            general ||
              'Não foi possível salvar. Se outra pessoa alterou esta estimativa, recarregue antes de tentar novamente.',
          ]);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((estimate) => {
        if (estimate?.id) {
          this.toasts.success('Estimativa salva', 'O backend recalculou a precificação comercial.');
          void this.router.navigate(['/app/estimates', estimate.id]);
        }
      });
  }

  protected fieldError(name: keyof typeof this.form.controls): string | null {
    const control = this.form.controls[name];
    if (!control.touched && !control.dirty) return null;
    return this.errorMapper.getApiError(control) ?? (control.invalid ? 'Valor inválido.' : null);
  }

  private patch(estimate: EstimateDetailsDto): void {
    this.form.patchValue({
      opportunityId: estimate.opportunityId ?? '',
      validUntil: estimate.validUntil?.substring(0, 10) ?? '',
      notes: estimate.notes ?? '',
      currency: estimate.currency ?? 'BRL',
      markupPercent: estimate.markupPercent ?? 0,
      discountAmount: estimate.discountAmount ?? 0,
      adjustmentAmount: estimate.adjustmentAmount ?? 0,
      rowVersion: estimate.rowVersion ?? null,
    });

    this.lines.clear();
    (estimate.lines ?? []).forEach((line) =>
      this.lines.push(
        this.createLine({
          laborRoleId: line.laborRoleId ?? '',
          description: line.description ?? '',
          hours: line.hours ?? null,
        }),
      ),
    );
    if (!this.lines.length) this.lines.push(this.createLine());

    this.assumptions.clear();
    (estimate.assumptions ?? []).forEach((item) =>
      this.assumptions.push(new FormControl(item.text ?? '', { nonNullable: true })),
    );
    this.outOfScope.clear();
    (estimate.outOfScope ?? []).forEach((item) =>
      this.outOfScope.push(new FormControl(item.text ?? '', { nonNullable: true })),
    );
  }

  private createLine(value?: {
    laborRoleId: string;
    description: string;
    hours: number | null;
  }): LineGroup {
    return new FormGroup({
      laborRoleId: new FormControl(value?.laborRoleId ?? '', {
        nonNullable: true,
        validators: [Validators.required],
      }),
      description: new FormControl(value?.description ?? '', { nonNullable: true }),
      hours: new FormControl<number | null>(value?.hours ?? null, [
        Validators.required,
        Validators.min(0.1),
      ]),
    });
  }

  private validateCurrentRates(lines: readonly EstimateLineRequest[], currency: string) {
    const roleIds = [...new Set(lines.map((line) => line.laborRoleId).filter(Boolean))];
    const referenceDate = new Date().toISOString().slice(0, 10);

    if (!roleIds.length) {
      return of([] as MissingRate[]);
    }

    return forkJoin(
      roleIds.map((laborRoleId) =>
        this.rateCard.getCurrentRate(laborRoleId, referenceDate, currency).pipe(
          map(() => null),
          catchError(() =>
            of({
              laborRoleId,
              label: this.laborRoleLabel(laborRoleId),
            }),
          ),
        ),
      ),
    ).pipe(map((results) => results.filter((item): item is MissingRate => item !== null)));
  }

  private laborRoleLabel(laborRoleId: string): string {
    const role = this.laborRoles().find((item) => item.id === laborRoleId);
    if (!role) return 'papel selecionado';
    return `${role.name ?? 'Papel'}${role.level ? ` - ${role.level}` : ''}`;
  }

  private buildMissingRateMessage(missingRates: readonly MissingRate[]): string {
    const labels = missingRates.map((item) => item.label).join(', ');
    return `Cadastre um preço vigente na Tabela de preços para: ${labels}. A estimativa usa esse valor/hora para calcular o total.`;
  }

  private toEstimateErrorMessage(message: string | null): string | null {
    if (!message) return null;

    const rateMatch = message.match(/taxa vigente nao encontrada para laborroleid ([0-9a-f-]+)/i);
    if (rateMatch?.[1]) {
      return this.buildMissingRateMessage([
        { laborRoleId: rateMatch[1], label: this.laborRoleLabel(rateMatch[1]) },
      ]);
    }

    if (/mais de uma taxa vigente encontrada/i.test(message)) {
      return 'Existe mais de um preço vigente para um dos papéis selecionados. Ajuste a vigência na Tabela de preços antes de salvar.';
    }

    return message;
  }
}
