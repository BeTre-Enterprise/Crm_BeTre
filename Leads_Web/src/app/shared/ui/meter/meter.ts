import { Component, Input } from '@angular/core';

/**
 * Medidor de proporção: uma trilha e um valor em texto ao lado.
 *
 * Probabilidade de fechamento, score de lead, consumo de orçamento — a mesma peça. Existia
 * escrita à mão em dois lugares (`opps-list__prob*` na listagem e `opp-card__prob*` no card do
 * board), com geometria levemente diferente entre eles e nenhuma garantia de continuarem
 * iguais.
 *
 * A TRILHA É DECORATIVA, de propósito. A tentação é marcá-la como `role="progressbar"`, mas aí
 * o mesmo número passa a ser anunciado duas vezes: uma pela barra, outra pelo texto ao lado. O
 * valor vive no texto, com um rótulo só para leitor de tela que diz o que aquele número
 * significa — sem ele, "85%" sozinho não informa nada.
 */
@Component({
  selector: 'app-meter',
  templateUrl: './meter.html',
  styleUrl: './meter.scss',
})
export class Meter {
  /** 0 a 100. Valores fora da faixa são presos ao limite, não deixados vazar da trilha. */
  @Input({ required: true }) percent = 0;

  /** O que o número significa, para quem só ouve. Ex.: "Probabilidade de fechamento". */
  @Input({ required: true }) label = '';

  /** `compact` para dentro de célula de tabela ou card; `full` ocupa a largura disponível. */
  @Input() width: 'compact' | 'full' = 'compact';

  protected get clamped(): number {
    if (!Number.isFinite(this.percent)) return 0;
    return Math.min(100, Math.max(0, this.percent));
  }
}
