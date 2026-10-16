import { Component, EventEmitter, Input, Output } from '@angular/core';

import { EntityTabs, type EntityTabItem } from '@shared/ui/entity-tabs/entity-tabs';

/**
 * As seções do contato.
 *
 * O contato não tem "pessoas" nem carteira comercial própria: ele participa dos negócios da
 * empresa. As seções seguem o que se pergunta sobre uma pessoa — quem é e como falar com
 * ela, em que negócios está, o que está agendado, o que está documentado e o que aconteceu.
 *
 * `Relacionamento` responde a duas perguntas que antes não tinham lugar: quando lembrar
 * desta pessoa, e o que ela aceita receber. As duas juntas porque quem abre a segunda
 * normalmente veio da primeira — vai mandar uma felicitação e precisa saber se pode.
 */
export type ContactTab =
  | 'summary'
  | 'opportunities'
  | 'activities'
  | 'relationship'
  | 'files'
  | 'history';

const TABS: readonly EntityTabItem[] = [
  { id: 'summary', label: 'Visão geral' },
  { id: 'opportunities', label: 'Oportunidades' },
  { id: 'activities', label: 'Atividades' },
  { id: 'relationship', label: 'Relacionamento' },
  { id: 'files', label: 'Arquivos' },
  { id: 'history', label: 'Histórico' },
];

export const CONTACT_TABS: readonly ContactTab[] = TABS.map((tab) => tab.id as ContactTab);

export function isContactTab(value: string | null | undefined): value is ContactTab {
  return CONTACT_TABS.includes((value ?? '') as ContactTab);
}

@Component({
  selector: 'app-contact-tabs',
  imports: [EntityTabs],
  templateUrl: './contact-tabs.html',
})
export class ContactTabs {
  @Input() active: ContactTab = 'summary';
  @Output() readonly activeChange = new EventEmitter<ContactTab>();

  protected readonly tabs = TABS;

  protected select(tab: string): void {
    if (isContactTab(tab)) {
      this.activeChange.emit(tab);
    }
  }
}
