import { Component, computed, input } from '@angular/core';

import { MoneyPipe } from '@shared/pipes/money.pipe';

import type { EstimateDto } from '../../models/estimates.models';

/** Um degrau da conta: o operador, o rótulo e o valor. */
export interface PricingStep {
  readonly operator: '' | '+' | '−' | '=';
  readonly label: string;
  readonly hint: string;
  readonly value: number;
  readonly emphasis: boolean;
}

/**
 * De onde veio o preço.
 *
 * A pergunta que esta caixa responde não é "quanto deu", que já está no título — é "por que
 * deu isso". Cinco números soltos em uma lista obrigavam o leitor a remontar a aritmética de
 * cabeça para descobrir qual entrou somando e qual entrou subtraindo; a cadeia mostra a conta
 * na ordem em que ela acontece.
 *
 * Degrau que vale zero não aparece. Um "Desconto − R$ 0,00" ocupa uma linha para informar que
 * nada aconteceu, e faz a caixa parecer mais complicada do que o orçamento é.
 *
 * Nenhum número é calculado aqui. Todos vêm da API, inclusive o markup, que é percentual e
 * não fração — havia um palpite de unidade pelo valor (`> 1 ? valor : valor * 100`) que
 * mostrava 0,5% como 50%.
 */
@Component({
  selector: 'app-pricing-summary',
  imports: [MoneyPipe],
  templateUrl: './pricing-summary.html',
  styleUrl: './pricing-summary.scss',
})
export class PricingSummary {
  readonly estimate = input<EstimateDto | null>(null);

  protected readonly currency = computed(() => this.estimate()?.currency ?? 'BRL');

  protected readonly finalPrice = computed(
    () => this.estimate()?.finalPrice ?? this.estimate()?.totalPrice ?? 0,
  );

  /** O markup em pontos percentuais, como a API o guarda. */
  protected readonly markupLabel = computed(() => {
    const markup = this.estimate()?.markupPercent ?? 0;
    return new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 }).format(markup);
  });

  protected readonly hasMarkup = computed(() => (this.estimate()?.markupPercent ?? 0) !== 0);

  protected readonly steps = computed<readonly PricingStep[]>(() => {
    const estimate = this.estimate();
    if (!estimate) return [];

    const steps: PricingStep[] = [
      {
        operator: '',
        label: 'Custo das linhas',
        hint: 'Horas × valor/hora do momento da composição',
        value: estimate.totalCost ?? 0,
        emphasis: false,
      },
    ];

    if ((estimate.markupPercent ?? 0) !== 0) {
      steps.push({
        operator: '=',
        label: 'Preço bruto',
        hint: `Custo com ${this.markupLabel()}% de markup`,
        value: estimate.grossPrice ?? 0,
        emphasis: false,
      });
    }

    if ((estimate.discountAmount ?? 0) !== 0) {
      steps.push({
        operator: '−',
        label: 'Desconto',
        hint: 'Abatimento negociado sobre o preço',
        value: estimate.discountAmount ?? 0,
        emphasis: false,
      });
    }

    if ((estimate.adjustmentAmount ?? 0) !== 0) {
      steps.push({
        operator: '+',
        label: 'Ajuste',
        hint: 'Correção final do documento',
        value: estimate.adjustmentAmount ?? 0,
        emphasis: false,
      });
    }

    steps.push({
      operator: '=',
      label: 'Preço final',
      hint: 'O que o cliente paga',
      value: this.finalPrice(),
      emphasis: true,
    });

    return steps;
  });
}
