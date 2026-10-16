/* eslint-disable */

import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationPurpose } from '../models/communication-purpose';
import { CommunicationTemplateCategory } from '../models/communication-template-category';
import { CommunicationTemplateRevisionDto } from '../models/communication-template-revision-dto';
export interface CommunicationTemplateDto {
  category: CommunicationTemplateCategory;
  channel: CommunicationChannel;

  /**
   * Identificador estavel usado pelas automacoes. Nao muda depois de criado.
   */
  code: string;
  createdAt: string;
  currentRevision?: CommunicationTemplateRevisionDto | null;
  currentRevisionNumber: number;
  id: string;
  isActive: boolean;
  name: string;

  /**
   * O mesmo vocabulario das preferencias, de proposito. Uma taxonomia propria aqui
   * obrigaria a traduzir para a do opt-out na hora de decidir se pode enviar.
   */
  purpose: CommunicationPurpose;
  updatedAt?: string | null;
}
