import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { EstimateDetailsDto } from '@features/estimates/models/estimates.models';
import { EstimatesService } from '@features/estimates/services/estimates.service';
import { OpportunitySelect } from '@features/opportunities/components/opportunity-select/opportunity-select';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { CurrencySelect } from '@shared/ui/currency-select/currency-select';
import { MoneyInput } from '@shared/ui/money-input/money-input';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { RichTextEditor } from '@shared/ui/rich-text-editor/rich-text-editor';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import {
  ProposalItemsEditor,
  ProposalItemGroup,
  RecurrenceEnd,
} from '../../components/proposal-items-editor/proposal-items-editor';
import { ProposalPricingSummary } from '../../components/proposal-pricing-summary/proposal-pricing-summary';
import type {
  NonFinancialConsideration,
  ProposalDetailsDto,
  ProposalItemDto,
  ProposalItemNature,
  ProposalItemRequest,
  ProposalRecurrenceFrequency,
  ProposalSectionRequest,
  ProposalUpsertRequest,
  ServiceCatalogOption,
} from '../../models/proposals.models';
import { ProposalsService } from '../../services/proposals.service';
import { InlineMessage } from '@shared/ui/feedback/inline-message/inline-message';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

type ProposalSectionGroup = FormGroup<{
  title: FormControl<string>;
  content: FormControl<string>;
  type: FormControl<'Text' | 'List' | 'Table' | 'RichText'>;
  isActive: FormControl<boolean>;
}>;

@Component({
  selector: 'app-proposal-form-page',
  imports: [CurrencySelect, DateField, ErrorState, FormErrorSummary, FormField, InlineMessage, LoadingState, MoneyInput, OpportunitySelect, PageHeader, ProposalItemsEditor, ProposalPricingSummary, ReactiveFormsModule, RichTextEditor, RouterLink, TextField, TextareaField],
  templateUrl: './proposal-form.html',
  styleUrl: './proposal-form.scss',
})
export class ProposalFormPage {
  private readonly proposals = inject(ProposalsService);
  private readonly estimates = inject(EstimatesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly errorMapper = inject(FormErrorMapper);

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly estimateId = this.route.snapshot.queryParamMap.get('estimateId') ?? '';
  protected readonly isEdit = this.id !== null;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly creatingFromEstimate = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly proposal = signal<ProposalDetailsDto | null>(null);
  protected readonly estimate = signal<EstimateDetailsDto | null>(null);
  protected readonly catalog = signal<readonly ServiceCatalogOption[]>([]);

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
    discountDescription: new FormControl('', { nonNullable: true }),
    adjustmentAmount: new FormControl<number | null>(0),
    adjustmentDescription: new FormControl('', { nonNullable: true }),
    showItemUnitPrices: new FormControl(true, { nonNullable: true }),
    showItemTotals: new FormControl(true, { nonNullable: true }),
    showMarkup: new FormControl(false, { nonNullable: true }),
    showInternalCosts: new FormControl(false, { nonNullable: true }),
    rowVersion: new FormControl<string | number[] | null>(null),
    items: new FormArray<ProposalItemGroup>([]),
    sections: new FormArray<ProposalSectionGroup>([]),
  });

  protected get items(): FormArray<ProposalItemGroup> {
    return this.form.controls.items;
  }

  protected get sections(): FormArray<ProposalSectionGroup> {
    return this.form.controls.sections;
  }

  protected addSection(): void {
    this.sections.push(this.createSection());
  }

  protected removeSection(index: number): void {
    this.sections.removeAt(index);
  }

  protected moveSection(index: number, direction: -1 | 1): void {
    const target = index + direction;
    if (target < 0 || target >= this.sections.length) return;
    const section = this.sections.at(index);
    this.sections.removeAt(index);
    this.sections.insert(target, section);
  }

  constructor() {
    this.proposals
      .serviceCatalog()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((page) => this.catalog.set(page.items ?? []));

    if (this.estimateId) {
      this.estimates
        .getById(this.estimateId)
        .pipe(
          catchError(() => of(null)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((estimate) => this.estimate.set(estimate));
    }

    if (!this.isEdit) {
      this.items.push(this.createItem());
      this.loading.set(false);
      return;
    }

    this.proposals
      .getById(this.id ?? '')
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a proposta.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (!proposal) return;
        this.proposal.set(proposal);
        this.patch(proposal);
        if (proposal.status !== 'Draft') {
          this.form.disable();
        }
      });
  }

  protected createFromEstimate(): void {
    if (!this.estimateId) return;
    this.creatingFromEstimate.set(true);
    this.proposals
      .createFromEstimate({ estimateId: this.estimateId })
      .pipe(
        catchError((error: unknown) => {
          const general = this.errorMapper.applyApiError(this.form, error);
          this.formErrors.set([
            general || 'Não foi possível criar a proposta a partir da estimativa.',
          ]);
          return of(null);
        }),
        finalize(() => this.creatingFromEstimate.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (proposal?.id) {
          this.toasts.success(
            'Proposta criada',
            'O snapshot comercial da estimativa foi preservado.',
          );
          void this.router.navigate(['/app/proposals', proposal.id]);
        }
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(['Informe oportunidade, moeda e ao menos um item válido.']);
      return;
    }

    const raw = this.form.getRawValue();
    const body: ProposalUpsertRequest = {
      validUntil: raw.validUntil || null,
      notes: raw.notes || null,
      currency: raw.currency || 'BRL',
      markupPercent: raw.markupPercent ?? 0,
      discountAmount: raw.discountAmount ?? 0,
      discountDescription: raw.discountDescription || null,
      adjustmentAmount: raw.adjustmentAmount ?? 0,
      adjustmentDescription: raw.adjustmentDescription || null,
      showItemUnitPrices: raw.showItemUnitPrices,
      showItemTotals: raw.showItemTotals,
      showMarkup: raw.showMarkup,
      showInternalCosts: raw.showInternalCosts,
      rowVersion: raw.rowVersion || null,
      // O filtro olha o título, e não a quantidade: o item sem cobrança tem quantidade zero
      // por definição, e descartá-lo aqui apagaria a contrapartida em silêncio — bem na hora
      // em que a pessoa acabou de descrevê-la.
      items: raw.items.filter((item) => item.title.trim()).map(this.toItemRequest),
      sections: raw.sections
        .filter((section) => section.title.trim() && section.content.trim())
        .map(
          (section, index): ProposalSectionRequest => ({
            title: section.title.trim(),
            content: section.content.trim(),
            type: 'RichText',
            sortOrder: index + 1,
            isActive: section.isActive,
          }),
        ),
    };

    this.saving.set(true);
    this.formErrors.set([]);
    const request$ = this.isEdit
      ? this.proposals.update(this.id ?? '', body)
      : this.proposals.create(raw.opportunityId, body);

    request$
      .pipe(
        catchError((error: unknown) => {
          const general = this.errorMapper.applyApiError(this.form, error);
          this.formErrors.set([
            general ||
              'Não foi possível salvar. Revise os itens ou recarregue caso a proposta tenha sido alterada.',
          ]);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (proposal?.id) {
          this.toasts.success('Proposta salva', 'A proposta comercial foi atualizada.');
          void this.router.navigate(['/app/proposals', proposal.id]);
        }
      });
  }

  /**
   * Traduz a linha do formulário para o que a API espera.
   *
   * Cada natureza manda só o que lhe pertence: recorrência não vai em taxa única, e preço não
   * vai em item sem cobrança. Enviar campo de outra natureza faria o backend recusar — ou,
   * pior, aceitar e guardar um dado que ninguém pediu.
   */
  private readonly toItemRequest = (item: {
    serviceCatalogItemId: string;
    title: string;
    description: string;
    nature: ProposalItemNature;
    quantity: number | null;
    unitPrice: number | null;
    recurrenceFrequency: ProposalRecurrenceFrequency | '';
    recurrenceInterval: number | null;
    recurrenceEnd: RecurrenceEnd;
    recurrenceEndAt: string;
    recurrenceCycleCount: number | null;
    consideration: NonFinancialConsideration | '';
  }): ProposalItemRequest => {
    const base: ProposalItemRequest = {
      serviceCatalogItemId: item.serviceCatalogItemId || null,
      title: item.title.trim(),
      description: item.description.trim() || null,
      nature: item.nature,
      quantity: 0,
      unitPrice: 0,
    };

    if (item.nature === 'NonFinancial') {
      return { ...base, consideration: item.consideration || null };
    }

    const financial: ProposalItemRequest = {
      ...base,
      quantity: Number(item.quantity ?? 0),
      unitPrice: Number(item.unitPrice ?? 0),
    };

    if (item.nature !== 'Recurring') return financial;

    return {
      ...financial,
      recurrenceFrequency: item.recurrenceFrequency || null,
      recurrenceInterval: item.recurrenceInterval ?? 1,
      // Data **ou** ciclos, nunca os dois: com ambos, o documento teria duas respostas para
      // "até quando". Prazo indeterminado é os dois ausentes, e é um caso real — não a
      // ausência de informação.
      recurrenceEndAt: item.recurrenceEnd === 'date' ? item.recurrenceEndAt || null : null,
      recurrenceCycleCount:
        item.recurrenceEnd === 'cycles' ? (item.recurrenceCycleCount ?? null) : null,
    };
  };

  protected fieldError(name: keyof typeof this.form.controls): string | null {
    const control = this.form.controls[name];
    if (!control.touched && !control.dirty) return null;
    return this.errorMapper.getApiError(control) ?? (control.invalid ? 'Valor inválido.' : null);
  }

  private patch(proposal: ProposalDetailsDto): void {
    this.form.patchValue({
      opportunityId: proposal.opportunityId ?? '',
      validUntil: proposal.validUntil ? proposal.validUntil.substring(0, 10) : '',
      notes: proposal.notes ?? '',
      currency: proposal.currency ?? 'BRL',
      markupPercent: proposal.markupPercent ?? 0,
      discountAmount: proposal.discountAmount ?? 0,
      discountDescription: proposal.discountDescription ?? '',
      adjustmentAmount: proposal.adjustmentAmount ?? 0,
      adjustmentDescription: proposal.adjustmentDescription ?? '',
      showItemUnitPrices: proposal.showItemUnitPrices !== false,
      showItemTotals: proposal.showItemTotals !== false,
      showMarkup: proposal.showMarkup === true,
      showInternalCosts: proposal.showInternalCosts === true,
      rowVersion: proposal.rowVersion ?? null,
    });

    this.items.clear();
    (proposal.items ?? []).forEach((item) => this.items.push(this.itemFrom(item)));
    if (!this.items.length) this.items.push(this.createItem());

    this.sections.clear();
    (proposal.sections ?? [])
      .slice()
      .sort((first, second) => (first.sortOrder ?? 0) - (second.sortOrder ?? 0))
      .forEach((section) =>
        this.sections.push(
          this.createSection({
            title: section.title ?? '',
            content: section.content ?? '',
            type: section.type ?? 'Text',
            isActive: section.isActive !== false,
          }),
        ),
      );
  }

  private createItem(): ProposalItemGroup {
    return ProposalItemsEditor.createItem();
  }

  /**
   * Recompõe a linha do formulário a partir do que a API devolveu.
   *
   * `isIndefinite` é derivado no backend — ausência de data e de ciclos —, e aqui ele volta a
   * ser a escolha explícita que a pessoa fez, porque um `select` precisa de um valor
   * selecionado.
   */
  private itemFrom(item: ProposalItemDto): ProposalItemGroup {
    const group = ProposalItemsEditor.createItem();
    const nature = item.nature ?? 'OneTime';

    group.patchValue({
      serviceCatalogItemId: item.serviceCatalogItemId ?? '',
      title: item.title ?? '',
      description: item.description ?? '',
      nature,
      quantity: item.quantity ?? 1,
      unitPrice: item.unitPrice ?? 0,
      recurrenceFrequency: item.recurrenceFrequency ?? 'Monthly',
      recurrenceInterval: item.recurrenceInterval ?? 1,
      recurrenceEnd: item.recurrenceEndAt
        ? 'date'
        : item.recurrenceCycleCount
          ? 'cycles'
          : 'indefinite',
      recurrenceEndAt: item.recurrenceEndAt ? item.recurrenceEndAt.substring(0, 10) : '',
      recurrenceCycleCount: item.recurrenceCycleCount ?? null,
      consideration: item.consideration ?? '',
    });

    return group;
  }

  private createSection(value?: {
    title: string;
    content: string;
    type: 'Text' | 'List' | 'Table' | 'RichText';
    isActive: boolean;
  }): ProposalSectionGroup {
    return new FormGroup({
      title: new FormControl(value?.title ?? '', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(160)],
      }),
      content: new FormControl(value?.content ?? '', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(8000)],
      }),
      type: new FormControl(value?.type ?? 'RichText', { nonNullable: true }),
      isActive: new FormControl(value?.isActive ?? true, { nonNullable: true }),
    });
  }
}
