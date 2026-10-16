import { Component, Input } from '@angular/core';

import { MoneyValue } from '@shared/ui/value/money-value';

import type { ProposalDetailsDto } from '../../models/proposals.models';

@Component({
  selector: 'app-proposal-pricing-summary',
  imports: [MoneyValue],
  templateUrl: './proposal-pricing-summary.html',
  styleUrl: './proposal-pricing-summary.scss',
})
export class ProposalPricingSummary {
  @Input() proposal: ProposalDetailsDto | null | undefined = null;

  /**
   * O markup, em pontos percentuais.
   *
   * Multiplicava por 100 porque a API guardava fração: `0.2` era 20%. Desde a CRM052 (#56) o
   * campo já é o percentual, e a multiplicação passou a mostrar `2000%` — o mesmo defeito que
   * a estimativa tinha, e que aqui ninguém tinha ido corrigir.
   */
  protected percent(value: number | null | undefined): string {
    return new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 }).format(value ?? 0);
  }
}
