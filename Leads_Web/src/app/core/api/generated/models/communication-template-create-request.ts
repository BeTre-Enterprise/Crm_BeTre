/* eslint-disable */

import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationPurpose } from '../models/communication-purpose';
import { CommunicationTemplateCategory } from '../models/communication-template-category';
export interface CommunicationTemplateCreateRequest {
  body: string;
  category: CommunicationTemplateCategory;
  channel: CommunicationChannel;
  code: string;
  name: string;
  purpose: CommunicationPurpose;

  /**
   * Obrigatorio no e-mail, recusado no WhatsApp.
   */
  subject?: string | null;

  /**
   * Toda variavel citada no texto como `{{ nome }}` precisa estar aqui, senao a
   * gravacao e recusada.
   */
  variables: Array<string>;
}
