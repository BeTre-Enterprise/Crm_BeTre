import { Component, Input, signal} from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';

import { MoneyPipe } from '@shared/pipes/money.pipe';
import { MoneyInput } from '@shared/ui/money-input/money-input';

import type {
  NonFinancialConsideration,
  ProposalItemNature,
  ProposalRecurrenceFrequency,
  ServiceCatalogOption,
} from '../../models/proposals.models';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { Listbox } from '@shared/ui/forms/listbox/listbox';
import type { Subscription } from 'rxjs';
import { DateField } from '@shared/ui/forms/date-field/date-field';

export type ProposalItemGroup = FormGroup<{
  serviceCatalogItemId: FormControl<string>;
  title: FormControl<string>;
  description: FormControl<string>;
  nature: FormControl<ProposalItemNature>;
  quantity: FormControl<number | null>;
  unitPrice: FormControl<number | null>;
  recurrenceFrequency: FormControl<ProposalRecurrenceFrequency | ''>;
  recurrenceInterval: FormControl<number | null>;
  recurrenceEnd: FormControl<RecurrenceEnd>;
  recurrenceEndAt: FormControl<string>;
  recurrenceCycleCount: FormControl<number | null>;
  consideration: FormControl<NonFinancialConsideration | ''>;
}>;

/** Como o recorrente termina. São três formas, e o documento só aceita uma por item (#62). */
export type RecurrenceEnd = 'indefinite' | 'date' | 'cycles';

/**
 * A composição comercial, item a item.
 *
 * A natureza que a Issue #62 modelou no domínio chega aqui: antes, uma mensalidade, uma taxa
 * única e uma contrapartida sem cobrança eram o mesmo formulário — quantidade × preço —, e
 * representar "sem cobrança" exigia digitar zero, que o cliente lê como "de graça" e o
 * relatório soma como venda.
 *
 * Os campos aparecem por natureza, e não todos de uma vez: um formulário que mostra
 * "frequência" para uma taxa única ensina que a pergunta não importa.
 */
@Component({
  selector: 'app-proposal-items-editor',
  imports: [DateField, FormField, Listbox, MoneyInput, MoneyPipe, ReactiveFormsModule, SelectField, TextField, TextareaField],
  templateUrl: './proposal-items-editor.html',
  styleUrl: './proposal-items-editor.scss',
})
export class ProposalItemsEditor {
  /**
   * O formulario chega de fora, e a tela le esse estado para decidir o que mostrar: se o
   * item cobra, se recorre, qual e o subtotal. Em Angular zoneless, escrever no controle
   * por codigo (`setValue` de um teste, `patchValue` de uma carga da API) nao marca esta
   * view como suja, e as condicoes ficariam desatualizadas ate o proximo evento — o Angular
   * acusa isso como NG0100. O contador abaixo transforma a mudanca do formulario em sinal,
   * e os metodos de leitura o consomem.
   */
  @Input({ required: true }) set items(value: FormArray<ProposalItemGroup>) {
    this.itemsRef = value;
    this.formSubscription?.unsubscribe();
    this.formSubscription = value.valueChanges.subscribe(() =>
      this.formVersion.update((version) => version + 1),
    );
  }

  get items(): FormArray<ProposalItemGroup> {
    return this.itemsRef;
  }

  private itemsRef!: FormArray<ProposalItemGroup>;
  private formSubscription?: Subscription;
  private readonly formVersion = signal(0);
  @Input() catalog: readonly ServiceCatalogOption[] = [];
  @Input() readonly = false;
  @Input() currency = 'BRL';

  protected readonly natures: readonly {
    value: ProposalItemNature;
    label: string;
    hint: string;
  }[] = [
    { value: 'OneTime', label: 'Cobrança única', hint: 'Entra pelo valor cheio no total.' },
    { value: 'Recurring', label: 'Recorrente', hint: 'Entra por um ciclo no total.' },
    { value: 'NonFinancial', label: 'Sem cobrança', hint: 'Não entra nos totais.' },
  ];

  protected readonly frequencies: readonly { value: ProposalRecurrenceFrequency; label: string }[] =
    [
      { value: 'Weekly', label: 'Semanal' },
      { value: 'Monthly', label: 'Mensal' },
      { value: 'Quarterly', label: 'Trimestral' },
      { value: 'SemiAnnual', label: 'Semestral' },
      { value: 'Annual', label: 'Anual' },
    ];

  /** Como a recorrencia termina: uma resposta so, e o vocabulario mora aqui. */
  protected readonly recurrenceEndOptions: readonly SelectOption[] = [
    { value: 'indefinite', label: 'Prazo indeterminado' },
    { value: 'date', label: 'Até uma data' },
    { value: 'cycles', label: 'Por um número de ciclos' },
  ];

  protected readonly considerations: readonly {
    value: NonFinancialConsideration;
    label: string;
  }[] = [
    { value: 'Case', label: 'Case de sucesso' },
    { value: 'Testimonial', label: 'Depoimento' },
    { value: 'Referral', label: 'Indicação' },
    { value: 'Partnership', label: 'Parceria' },
    { value: 'MarketAccess', label: 'Acesso a mercado' },
    { value: 'Validation', label: 'Validação' },
    { value: 'Other', label: 'Outra' },
  ];

  protected addItem(): void {
    if (this.readonly) return;
    this.items.push(ProposalItemsEditor.createItem());
  }

  protected removeItem(index: number): void {
    if (this.readonly || this.items.length <= 1) return;
    this.items.removeAt(index);
  }

  /**
   * Muda a ordem do item na composição.
   *
   * A sequência vai junto para o documento e para o PDF (#58/#65), então ela é conteúdo — e
   * não pode depender de arrastar, que exclui quem usa teclado.
   */
  protected move(index: number, to: 'up' | 'down' | 'top' | 'bottom'): void {
    if (this.readonly) return;

    const target =
      to === 'up'
        ? index - 1
        : to === 'down'
          ? index + 1
          : to === 'top'
            ? 0
            : this.items.length - 1;

    if (target < 0 || target >= this.items.length || target === index) return;

    const item = this.items.at(index);
    this.items.removeAt(index);
    this.items.insert(target, item);
  }

  /** Metodo, e nao computed: `catalog` chega por @Input classico, sem signal. */
  protected catalogOptions(): readonly SelectOption[] {
    return [
      { value: '', label: 'Item customizado' },
      ...this.catalog.map((option) => ({ value: option.id ?? '', label: option.name ?? '' })),
    ];
  }

  /**
   * O Listbox nao e um ControlValueAccessor de proposito: quem escreve no formulario e o
   * editor. Nesta tela isso resolve um problema real — o proprio pai le `nature` e
   * `recurrenceEnd` para decidir o que mostrar, e escrever pelo evento mantem a view dele
   * em dia. Com o campo escrevendo por signal, as condicoes do pai so seriam reavaliadas no
   * checkNoChanges e o Angular acusaria NG0100.
   */
  protected setNature(item: ProposalItemGroup, value: string): void {
    item.controls.nature.setValue(value as ProposalItemNature);
  }

  protected setRecurrenceEnd(item: ProposalItemGroup, value: string): void {
    item.controls.recurrenceEnd.setValue(value as RecurrenceEnd);
  }

  protected chooseCatalog(index: number, value: string): void {
    this.items.at(index).controls.serviceCatalogItemId.setValue(value);
    this.applyCatalog(index);
  }

  protected applyCatalog(index: number): void {
    const control = this.items.at(index);
    const id = control.controls.serviceCatalogItemId.value;
    const option = this.catalog.find((item) => item.id === id);
    if (option?.name && !control.controls.title.value) {
      control.controls.title.setValue(option.name);
    }
  }

  protected isRecurring(item: ProposalItemGroup): boolean {
    this.formVersion();
    return item.controls.nature.value === 'Recurring';
  }

  protected isNonFinancial(item: ProposalItemGroup): boolean {
    this.formVersion();
    return item.controls.nature.value === 'NonFinancial';
  }

  protected natureHint(item: ProposalItemGroup): string {
    this.formVersion();
    return this.natures.find((x) => x.value === item.controls.nature.value)?.hint ?? '';
  }

  /**
   * O subtotal da linha que está sendo digitada.
   *
   * É a única conta que o Web faz, e é uma **prévia** da linha em edição — não um total. Custo,
   * markup, desconto, ajuste e preço final vêm da API, que é onde a regra de preço mora; o Web
   * repeti-la criaria uma segunda resposta para "quanto custa".
   */
  protected lineSubtotal(item: ProposalItemGroup): number | null {
    this.formVersion();
    if (this.isNonFinancial(item)) return null;
    return Number(item.controls.quantity.value ?? 0) * Number(item.controls.unitPrice.value ?? 0);
  }

  static createItem(): ProposalItemGroup {
    return new FormGroup({
      serviceCatalogItemId: new FormControl('', { nonNullable: true }),
      title: new FormControl('', { nonNullable: true }),
      description: new FormControl('', { nonNullable: true }),
      nature: new FormControl<ProposalItemNature>('OneTime', { nonNullable: true }),
      quantity: new FormControl<number | null>(1),
      unitPrice: new FormControl<number | null>(0),
      recurrenceFrequency: new FormControl<ProposalRecurrenceFrequency | ''>('Monthly', {
        nonNullable: true,
      }),
      recurrenceInterval: new FormControl<number | null>(1),
      recurrenceEnd: new FormControl<RecurrenceEnd>('indefinite', { nonNullable: true }),
      recurrenceEndAt: new FormControl('', { nonNullable: true }),
      recurrenceCycleCount: new FormControl<number | null>(null),
      consideration: new FormControl<NonFinancialConsideration | ''>('', { nonNullable: true }),
    });
  }
}
