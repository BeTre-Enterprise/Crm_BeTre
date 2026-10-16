import type { Capability } from '@core/api/generated';

/**
 * Os quatro andares da navegação, do que se usa todo dia ao que se configura uma vez.
 *
 * A ordem aqui é a ordem na tela, e ela é a mensagem: quem abre o CRM para trabalhar encontra
 * o dia e o funil antes de qualquer configuração. Antes, catálogo, papéis e tabela de preços
 * moravam em `Comercial`, com o mesmo peso visual de Propostas — três destinos que mudam
 * algumas vezes por ano competindo com o que se abre toda manhã.
 */
export type NavigationGroupId = 'operation' | 'commercial' | 'configuration' | 'administration';

export interface NavigationItem {
  readonly label: string;
  readonly route: string;
  readonly icon: string;
  /**
   * O que a sessão precisa poder fazer para o item aparecer.
   *
   * Precisa bater com o que o guard da rota exige: item visível que o guard recusa vira
   * um menu que leva a `/forbidden`, e item escondido numa rota liberada some do produto
   * sem ninguém perceber. Um teste compara as duas listas.
   */
  readonly capabilities: readonly Capability[];
  readonly exact?: boolean;
}

export interface NavigationGroup {
  readonly id: NavigationGroupId;
  readonly label: string;
  readonly items: readonly NavigationItem[];
}
