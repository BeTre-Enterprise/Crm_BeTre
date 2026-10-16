import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import type { LeadStatus } from '@core/api/generated';
import { CanDirective } from '@shared/directives/can.directive';

/**
 * As ações de um lead, conforme o ponto do ciclo em que ele está.
 *
 * A barra mostrava sempre as mesmas seis ações. Um lead já convertido continuava
 * oferecendo "Converter" e "Descartar" — dois botões que a API recusa —, e a pessoa só
 * descobria depois de clicar. Oferecer o que não é possível não é generosidade: é
 * transformar cada clique num teste.
 *
 * `Processed` e `Discarded` são terminais de propósito (`LeadLifecycle`): a conversão e o
 * descarte são o que a triagem mede, e desfazê-los pela tela apagaria a medida em vez de
 * corrigi-la. Por isso não existe "restaurar" — e a tela diz isso, em vez de simplesmente
 * não ter o botão.
 */
@Component({
  selector: 'app-lead-actions',
  imports: [CanDirective, RouterLink],
  templateUrl: './lead-actions.html',
  styleUrl: './lead-actions.scss',
})
export class LeadActions {
  readonly leadId = input.required<string>();
  readonly status = input<LeadStatus | string | null | undefined>(null);

  /** Converter, e não "qualificar": o que o botão abre cria empresa, contato e — se fizer sentido — oportunidade. */
  readonly convert = output<void>();
  readonly assign = output<void>();
  readonly processed = output<void>();
  readonly discard = output<void>();

  protected readonly isConverted = computed(() => this.status() === 'Processed');
  protected readonly isDiscarded = computed(() => this.status() === 'Discarded');
  protected readonly isTerminal = computed(() => this.isConverted() || this.isDiscarded());

  /**
   * O que a tela explica quando não há mais o que decidir.
   *
   * Barra vazia se lê como tela quebrada; a frase diz que o lead chegou ao fim e onde o
   * trabalho continua.
   */
  protected readonly terminalNote = computed(() => {
    if (this.isConverted()) {
      return 'Lead convertido. O trabalho comercial segue na empresa, no contato e na oportunidade gerados; os dados de captura ficam como registro do que chegou.';
    }

    if (this.isDiscarded()) {
      return 'Lead descartado com motivo registrado. O descarte é o que a triagem mede — para retomar este cliente, crie um lead novo em vez de reabrir este.';
    }

    return '';
  });
}
