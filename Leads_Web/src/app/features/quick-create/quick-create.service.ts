import { Injectable, computed, signal } from '@angular/core';

import type { Capability } from '@core/api/generated';

/** O que o Quick Create sabe criar sem sair da tela. */
export type QuickCreateKind = 'company' | 'contact' | 'activity' | 'opportunity';

/**
 * O que a tela de origem já sabe, e o formulário não deveria perguntar de novo.
 *
 * Quem está na página de uma empresa e clica "novo contato" já respondeu "qual empresa".
 * Perguntar outra vez é o tipo de passo que faz alguém preferir não cadastrar.
 */
export interface QuickCreateContext {
  readonly companyId?: string;
  readonly companyName?: string;
  readonly contactId?: string;
  readonly opportunityId?: string;
}

export interface QuickCreateRequest {
  readonly kind: QuickCreateKind;
  readonly context: QuickCreateContext;
}

/** A capability que cada criação exige — a mesma que o guard da página completa exige. */
export const QUICK_CREATE_CAPABILITY: Record<QuickCreateKind, Capability> = {
  company: 'companies.write',
  contact: 'contacts.write',
  activity: 'activities.write',
  opportunity: 'opportunities.write',
};

export const QUICK_CREATE_LABEL: Record<QuickCreateKind, string> = {
  company: 'Empresa',
  contact: 'Contato',
  activity: 'Atividade',
  opportunity: 'Oportunidade',
};

/**
 * Quem está aberto, e com que contexto.
 *
 * Um serviço, e não um `@Input` encadeado: a gaveta vive no layout, e quem pede para abrir
 * pode ser a barra lateral, uma tela de detalhe ou um botão dentro de um painel. Passar isso
 * por entradas obrigaria cada tela intermediária a repassar um estado que não é dela.
 */
@Injectable({ providedIn: 'root' })
export class QuickCreateService {
  private readonly request = signal<QuickCreateRequest | null>(null);

  readonly current = this.request.asReadonly();
  readonly isOpen = computed(() => this.request() !== null);

  open(kind: QuickCreateKind, context: QuickCreateContext = {}): void {
    this.request.set({ kind, context });
  }

  close(): void {
    this.request.set(null);
  }
}
