/* eslint-disable */

export interface CommunicationTemplateRevisionDto {
  body: string;
  createdAt: string;
  id: string;

  /**
   * Comeca em 1 e so cresce. E o que o historico de envio guarda.
   */
  number: number;
  subject?: string | null;

  /**
   * Lista explicita, e nao inferida do texto: inferir faria de qualquer erro de
   * digitacao uma variavel nova e valida, que renderizaria vazio.
   */
  variables: Array<string>;
}
