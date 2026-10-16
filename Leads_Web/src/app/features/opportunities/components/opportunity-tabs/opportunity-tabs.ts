import { Component, EventEmitter, Input, Output } from '@angular/core';

import { EntityTabs, type EntityTabItem } from '@shared/ui/entity-tabs/entity-tabs';

/**
 * As seções do negócio.
 *
 * A tela empilhava tudo numa coluna só — resumo, histórico de etapas, timeline, notas e
 * anexos — e a pessoa rolava a página inteira para achar a próxima ação. As seções agora
 * seguem a execução do negócio: onde ele está, o que está agendado, o que foi proposto, o
 * que está documentado e como ele chegou até aqui.
 */
export type OpportunityTab = 'summary' | 'activities' | 'commercial' | 'files' | 'history';

const TABS: readonly EntityTabItem[] = [
  { id: 'summary', label: 'Visão geral' },
  { id: 'activities', label: 'Atividades' },
  { id: 'commercial', label: 'Estimativas e propostas' },
  { id: 'files', label: 'Arquivos' },
  { id: 'history', label: 'Histórico' },
];

export const OPPORTUNITY_TABS: readonly OpportunityTab[] = TABS.map(
  (tab) => tab.id as OpportunityTab,
);

export function isOpportunityTab(value: string | null | undefined): value is OpportunityTab {
  return OPPORTUNITY_TABS.includes((value ?? '') as OpportunityTab);
}

@Component({
  selector: 'app-opportunity-tabs',
  imports: [EntityTabs],
  templateUrl: './opportunity-tabs.html',
})
export class OpportunityTabs {
  @Input() active: OpportunityTab = 'summary';
  @Output() readonly activeChange = new EventEmitter<OpportunityTab>();

  protected readonly tabs = TABS;

  protected select(tab: string): void {
    if (isOpportunityTab(tab)) {
      this.activeChange.emit(tab);
    }
  }
}
