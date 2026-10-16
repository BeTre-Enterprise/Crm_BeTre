/* eslint-disable */

import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationPurpose } from '../models/communication-purpose';
import { DeliveryFailureKind } from '../models/delivery-failure-kind';
import { DeliverySkipReason } from '../models/delivery-skip-reason';
import { DeliveryStatus } from '../models/delivery-status';
export interface CommunicationDeliveryDto {
  attempts: number;

  /**
   * Se a API considera seguro tentar de novo. A interface nao decide isso sozinha: um
   * botao de retry que aparece quando o servidor recusaria e um botao que mente.
   */
  canRetry: boolean;
  channel: CommunicationChannel;
  companyId?: string | null;
  contactId: string;
  createdAt: string;
  failureKind: DeliveryFailureKind;
  id: string;
  occurrenceYear: number;
  purpose: CommunicationPurpose;
  ruleId: string;
  ruleName?: string | null;
  scheduledFor: string;
  sentAt?: string | null;
  skipReason: DeliverySkipReason;
  status: DeliveryStatus;
  templateId: string;

  /**
   * O numero basta para recuperar exatamente o que saiu: a revisao e imutavel. Guardar
   * uma copia do texto aqui criaria duas versoes do mesmo conteudo para manter em dia.
   */
  templateRevisionNumber: number;
}
