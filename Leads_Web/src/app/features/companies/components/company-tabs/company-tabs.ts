import { Component, EventEmitter, Input, Output } from '@angular/core';

import { EntityTabs, type EntityTabItem } from '@shared/ui/entity-tabs/entity-tabs';

/**
 * As seções da conta.
 *
 * O detalhe tinha "Resumo, Contatos, Projetos, Timeline, Notas, Anexos" — uma lista que
 * misturava o que é relacionamento com o que é registro. As seções agora seguem o trabalho:
 * quem é a conta, quem são as pessoas, o que está em negociação, o que está agendado, o que
 * já foi proposto, o que está documentado e o que aconteceu.
 *
 * A faixa em si é do Design System (`EntityTabs`): aqui mora só a lista de seções da conta.
 */
export type CompanyTab =
  | 'summary'
  | 'contacts'
  | 'opportunities'
  | 'activities'
  | 'commercial'
  | 'files'
  | 'history';

const TABS: readonly EntityTabItem[] = [
  { id: 'summary', label: 'Visão geral' },
  { id: 'contacts', label: 'Pessoas' },
  { id: 'opportunities', label: 'Oportunidades' },
  { id: 'activities', label: 'Atividades' },
  { id: 'commercial', label: 'Comercial' },
  { id: 'files', label: 'Arquivos' },
  { id: 'history', label: 'Histórico' },
];

export const COMPANY_TABS: readonly CompanyTab[] = TABS.map((tab) => tab.id as CompanyTab);

export function isCompanyTab(value: string | null | undefined): value is CompanyTab {
  return COMPANY_TABS.includes((value ?? '') as CompanyTab);
}

@Component({
  selector: 'app-company-tabs',
  imports: [EntityTabs],
  templateUrl: './company-tabs.html',
})
export class CompanyTabs {
  @Input() active: CompanyTab = 'summary';
  @Output() readonly activeChange = new EventEmitter<CompanyTab>();

  protected readonly tabs = TABS;

  protected select(tab: string): void {
    if (isCompanyTab(tab)) {
      this.activeChange.emit(tab);
    }
  }
}
