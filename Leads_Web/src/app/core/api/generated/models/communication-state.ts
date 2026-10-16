/* eslint-disable */

/**
 * `Unknown` **nao e consentimento**: converter ausencia em permissao e o erro que
 * transforma uma base de contatos em lista de disparo. `Blocked` difere de `OptOut` porque
 * nao aceita a excecao transacional.
 */
export type CommunicationState = 'Unknown' | 'OptIn' | 'OptOut' | 'Blocked';

