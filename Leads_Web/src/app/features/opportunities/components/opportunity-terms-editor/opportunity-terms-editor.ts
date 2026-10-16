import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, of } from 'rxjs';

import type {
  OpportunityCommercialSummary,
  OpportunityTerm,
  OpportunityTermCounterpart,
  OpportunityTermFrequency,
  OpportunityTermNature,
} from '@core/api/generated';
import { ToastService } from '@core/services/toast.service';
import { MoneyInput } from '@shared/ui/money-input/money-input';
import { MoneyValue } from '@shared/ui/value/money-value';
import { EmptyState } from '@shared/ui/states/empty-state';

import { OpportunitiesService } from '../../services/opportunities.service';
import type { SelectOption } from '@shared/ui/forms/select-option';
import { Listbox } from '@shared/ui/forms/listbox/listbox';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

/** Como o prazo de um termo recorrente é dito: por ciclos, por data ou sem fim. */
type DurationMode = 'cycles' | 'dates' | 'indefinite';

const NATURE_LABELS: Record<OpportunityTermNature, string> = {
  OneTime: 'Único',
  Recurring: 'Recorrente',
  NonFinancial: 'Sem cobrança',
};

const FREQUENCY_LABELS: Record<OpportunityTermFrequency, string> = {
  Monthly: 'Mensal',
  Quarterly: 'Trimestral',
  SemiAnnual: 'Semestral',
  Annual: 'Anual',
  Custom: 'A cada N meses',
};

const COUNTERPART_LABELS: Record<OpportunityTermCounterpart, string> = {
  Pilot: 'Piloto / prova de conceito',
  Barter: 'Permuta',
  Institutional: 'Institucional',
  Partnership: 'Parceria',
  Other: 'Outra',
};

/**
 * A composição de valor de um negócio.
 *
 * "R$ 15.000 de setup e R$ 3.000 por mês durante 12 meses" tinha de virar um número só, e
 * quem lia depois não sabia qual: o total, a mensalidade ou o setup. Aqui cada linha diz a
 * própria natureza, e o formulário só pede o que aquela natureza precisa — um termo único
 * não pergunta frequência, e um piloto sem cobrança não pergunta valor.
 *
 * O resumo (Único, MRR, ARR, TCV) vem calculado do servidor. Repetir a fórmula aqui criaria
 * a segunda resposta para a mesma conta, e a divergência só apareceria no fechamento do mês.
 */
@Component({
  selector: 'app-opportunity-terms-editor',
  imports: [DateField, EmptyState, FormField, Listbox, MoneyInput, MoneyValue, ReactiveFormsModule],
  templateUrl: './opportunity-terms-editor.html',
  styleUrl: './opportunity-terms-editor.scss',
})
export class OpportunityTermsEditor {
  private readonly opportunities = inject(OpportunitiesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly opportunityId = input.required<string>();
  /**
   * Se a tela pode escrever. Vem decidido pela capability da ação (`opportunities.write`),
   * e não por papel: quem pode editar o negócio pode compor o valor dele.
   */
  readonly editable = input(false);

  protected readonly terms = signal<readonly OpportunityTerm[]>([]);
  protected readonly summary = signal<OpportunityCommercialSummary | null>(null);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly formOpen = signal(false);
  protected readonly formError = signal('');

  protected readonly natureOptions = Object.entries(NATURE_LABELS) as [
    OpportunityTermNature,
    string,
  ][];
  protected readonly frequencyOptions = Object.entries(FREQUENCY_LABELS) as [
    OpportunityTermFrequency,
    string,
  ][];
  protected readonly counterpartOptions = Object.entries(COUNTERPART_LABELS) as [
    OpportunityTermCounterpart,
    string,
  ][];

  protected readonly frequencySelectOptions: readonly SelectOption[] = this.frequencyOptions.map(
    ([value, label]) => ({ value, label }),
  );

  protected readonly counterpartSelectOptions: readonly SelectOption[] =
    this.counterpartOptions.map(([value, label]) => ({ value, label }));

  protected readonly form = new FormGroup({
    label: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    nature: new FormControl<OpportunityTermNature>('OneTime', { nonNullable: true }),
    amount: new FormControl<number | null>(null),
    frequency: new FormControl<OpportunityTermFrequency>('Monthly', { nonNullable: true }),
    intervalMonths: new FormControl<number | null>(null),
    durationMode: new FormControl<DurationMode>('cycles', { nonNullable: true }),
    cycleCount: new FormControl<number | null>(12),
    startDate: new FormControl('', { nonNullable: true }),
    endDate: new FormControl('', { nonNullable: true }),
    counterpart: new FormControl<OpportunityTermCounterpart>('Pilot', { nonNullable: true }),
    description: new FormControl('', { nonNullable: true }),
  });

  /**
   * O app é zoneless: sem ler o formulário como sinal, trocar a natureza não repintaria os
   * campos que dependem dela, e a pessoa continuaria vendo "frequência" num termo único.
   */
  private readonly formValue = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  protected readonly nature = computed(() => this.formValue()?.nature ?? 'OneTime');
  protected readonly isFinancial = computed(() => this.nature() !== 'NonFinancial');
  protected readonly isRecurring = computed(() => this.nature() === 'Recurring');

  /**
   * O menu do DS nao e um ControlValueAccessor: quem escreve no formulario e o editor. Aqui
   * isso e vantagem — `frequency` decide se o campo de intervalo aparece, e escrever pelo
   * evento mantem a view do pai em dia.
   */
  protected setFrequency(value: string): void {
    this.form.controls.frequency.setValue(value as OpportunityTermFrequency);
  }

  protected setCounterpart(value: string): void {
    this.form.controls.counterpart.setValue(value as OpportunityTermCounterpart);
  }

  protected readonly isCustomFrequency = computed(
    () => this.isRecurring() && this.formValue()?.frequency === 'Custom',
  );
  protected readonly durationMode = computed<DurationMode>(
    () => this.formValue()?.durationMode ?? 'cycles',
  );

  constructor() {
    // `input.required` só tem valor depois do primeiro binding; o load acontece no primeiro
    // ciclo por isso, e não no construtor.
    queueMicrotask(() => this.reload());
  }

  protected reload(): void {
    const id = this.opportunityId();
    if (!id) return;

    this.loading.set(true);

    this.opportunities
      .terms(id)
      .pipe(
        catchError(() => of([] as readonly OpportunityTerm[])),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((terms) => this.terms.set(terms));

    this.opportunities
      .commercialSummary(id)
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((summary) => this.summary.set(summary));
  }

  protected natureLabel(nature: OpportunityTermNature | undefined): string {
    return nature ? NATURE_LABELS[nature] : '—';
  }

  /** Como a duração de um termo aparece na lista, em uma linha. */
  protected durationLabel(term: OpportunityTerm): string {
    if (term.nature !== 'Recurring') return '';
    if (term.isIndefinite) return 'prazo indeterminado';
    if (term.cycleCount) return `${term.cycleCount} ciclo(s)`;
    if (term.startDate && term.endDate) return `${term.startDate} a ${term.endDate}`;
    return 'sem duração definida';
  }

  protected frequencyLabel(term: OpportunityTerm): string {
    if (term.nature !== 'Recurring' || !term.frequency) return '';
    if (term.frequency === 'Custom') return `a cada ${term.intervalMonths ?? '?'} meses`;
    return FREQUENCY_LABELS[term.frequency];
  }

  protected counterpartLabel(term: OpportunityTerm): string {
    return term.counterpart ? COUNTERPART_LABELS[term.counterpart] : '';
  }

  protected startCreate(): void {
    this.editingId.set(null);
    this.formError.set('');
    this.form.reset({
      label: '',
      nature: 'OneTime',
      amount: null,
      frequency: 'Monthly',
      intervalMonths: null,
      durationMode: 'cycles',
      cycleCount: 12,
      startDate: '',
      endDate: '',
      counterpart: 'Pilot',
      description: '',
    });
    this.formOpen.set(true);
  }

  protected startEdit(term: OpportunityTerm): void {
    this.editingId.set(term.id ?? null);
    this.formError.set('');
    this.form.reset({
      label: term.label ?? '',
      nature: term.nature ?? 'OneTime',
      amount: term.amount ?? null,
      frequency: term.frequency ?? 'Monthly',
      intervalMonths: term.intervalMonths ?? null,
      durationMode: term.isIndefinite ? 'indefinite' : term.cycleCount ? 'cycles' : 'dates',
      cycleCount: term.cycleCount ?? null,
      startDate: term.startDate ?? '',
      endDate: term.endDate ?? '',
      counterpart: term.counterpart ?? 'Pilot',
      description: term.description ?? '',
    });
    this.formOpen.set(true);
  }

  protected cancelEdit(): void {
    this.formOpen.set(false);
    this.editingId.set(null);
    this.formError.set('');
  }

  /**
   * O que o domínio recusa, o formulário recusa antes.
   *
   * Deixar o servidor responder 400 funciona, mas custa uma ida e volta para a pessoa
   * descobrir que faltava o valor — e a mensagem chega longe do campo que a causou.
   */
  protected localError(): string | null {
    const value = this.form.getRawValue();

    if (!value.label.trim()) return 'Dê um nome ao termo: "Setup", "Mensalidade", "Piloto".';

    if (value.nature === 'NonFinancial') {
      return value.description.trim()
        ? null
        : 'Descreva a contrapartida: um termo sem cobrança precisa dizer o que a BeTre recebe.';
    }

    if (value.amount === null || Number(value.amount) <= 0)
      return 'Informe um valor maior que zero.';

    if (value.nature !== 'Recurring') return null;

    if (value.frequency === 'Custom' && (value.intervalMonths ?? 0) < 1)
      return 'Frequência personalizada exige o intervalo em meses.';

    if (value.durationMode === 'cycles' && (value.cycleCount ?? 0) < 1)
      return 'Informe quantos ciclos foram contratados.';

    if (value.durationMode === 'dates') {
      if (!value.startDate || !value.endDate)
        return 'Informe início e fim, ou escolha outra forma de duração.';
      if (value.endDate < value.startDate) return 'A data de fim não pode ser anterior ao início.';
    }

    return null;
  }

  protected save(): void {
    const error = this.localError();
    if (error) {
      this.form.markAllAsTouched();
      this.formError.set(error);
      return;
    }

    const id = this.opportunityId();
    const value = this.form.getRawValue();
    const recurring = value.nature === 'Recurring';

    const body = {
      label: value.label.trim(),
      nature: value.nature,
      amount: value.nature === 'NonFinancial' ? null : value.amount,
      frequency: recurring ? value.frequency : null,
      intervalMonths: recurring && value.frequency === 'Custom' ? value.intervalMonths : null,
      startDate: value.startDate || null,
      endDate: recurring && value.durationMode === 'dates' ? value.endDate || null : null,
      cycleCount: recurring && value.durationMode === 'cycles' ? value.cycleCount : null,
      isIndefinite: recurring && value.durationMode === 'indefinite',
      counterpart: value.nature === 'NonFinancial' ? value.counterpart : null,
      description: value.description.trim() || null,
      sortOrder: this.terms().length,
    };

    const editingId = this.editingId();
    const request$ = editingId
      ? this.opportunities.updateTerm(id, editingId, body)
      : this.opportunities.createTerm(id, body);

    this.saving.set(true);
    request$
      .pipe(
        catchError(() => {
          this.formError.set('Não foi possível salvar o termo. Revise os campos e tente de novo.');
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((term) => {
        if (!term) return;
        this.formOpen.set(false);
        this.editingId.set(null);
        this.toasts.success('Termo salvo', 'A composição de valor do negócio foi atualizada.');
        this.reload();
      });
  }

  protected remove(term: OpportunityTerm): void {
    if (!term.id) return;

    this.opportunities
      .deleteTerm(this.opportunityId(), term.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível remover', 'Tente novamente.');
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.reload());
  }
}
