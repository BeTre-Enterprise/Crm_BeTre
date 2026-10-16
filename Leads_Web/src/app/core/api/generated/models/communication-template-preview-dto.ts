/* eslint-disable */

import { TemplateRenderFailure } from '../models/template-render-failure';
export interface CommunicationTemplatePreviewDto {
  body?: string | null;
  failure: TemplateRenderFailure;

  /**
   * O mesmo corpo com tudo escapado e quebra de linha virando `<br>`. E o unico
   * lugar em que texto de template vira HTML: nenhuma marcacao sobrevive a
   * codificacao, entao um contato chamado `<script>` nao executa nada.
   */
  htmlBody?: string | null;

  /**
   * Os nomes que causaram a recusa. Vazio quando renderizou.
   */
  offending: Array<string>;
  rendered: boolean;
  subject?: string | null;
  variables: Array<string>;
}
