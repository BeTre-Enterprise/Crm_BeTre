import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export type MetricTone = 'default' | 'good' | 'attention' | 'bad';

/**
 * Um número do Painel, com o que ele significa e o que sustenta a leitura.
 *
 * Três coisas que o cartão faz e o cartão anterior não fazia:
 *
 * - **Ausência tem palavra.** Um valor nulo vira "Sem dados no período", e não `0`. Zero é uma
 *   afirmação — "perdemos tudo", "fecha no mesmo dia" —, e nenhuma delas é verdade quando o
 *   que houve foi não ter casos.
 * - **A amostra aparece.** "38%" não diz se são 3 de 8 ou 380 de 1000, e as duas leituras
 *   sustentam decisões diferentes. `support` carrega essa frase.
 * - **A cor não decide sozinha.** Cada tom vem acompanhado de um símbolo e de texto: quem não
 *   distingue as cores, ou lê por leitor de tela, recebe a mesma informação.
 */
@Component({
  selector: 'app-metric-card',
  imports: [RouterLink],
  templateUrl: './metric-card.html',
  styleUrl: './metric-card.scss',
})
export class MetricCard {
  readonly label = input.required<string>();

  /** Já formatado. O cartão não calcula nem arredonda — quem faz conta é o servidor. */
  readonly value = input<string | null>(null);

  /** O que a métrica mede, em uma frase. */
  readonly definition = input<string>('');

  /** O que sustenta o número: "3 de 8 negócios fechados", "12 negócios na amostra". */
  readonly support = input<string>('');

  readonly tone = input<MetricTone>('default');
  readonly route = input<string | null>(null);

  /** A frase que substitui o número quando não há dado. */
  readonly emptyLabel = input<string>('Sem dados no período');

  protected readonly hasValue = computed(() => this.value() !== null && this.value() !== '');

  /**
   * O símbolo do tom.
   *
   * Não é enfeite: é o que faz a informação sobreviver a daltonismo, a tema de alto contraste
   * e a leitor de tela.
   */
  protected readonly symbol = computed(() => {
    switch (this.tone()) {
      case 'good':
        return '▲';
      case 'bad':
        return '▼';
      case 'attention':
        return '!';
      default:
        return '';
    }
  });

  protected readonly toneLabel = computed(() => {
    switch (this.tone()) {
      case 'good':
        return 'Acima do esperado';
      case 'bad':
        return 'Abaixo do esperado';
      case 'attention':
        return 'Merece atenção';
      default:
        return '';
    }
  });
}
