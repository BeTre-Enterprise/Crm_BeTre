/* eslint-disable */

import { AutomationRuleType } from '../models/automation-rule-type';
import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationPurpose } from '../models/communication-purpose';
export interface AutomationRuleDto {
  channel: CommunicationChannel;
  createdAt: string;
  id: string;
  isActive: boolean;
  name: string;
  purpose: CommunicationPurpose;

  /**
   * Hora local a partir da qual a regra pode rodar. Existe para nao mandar felicitacao as 3 da manha.
   */
  sendHourLocal: number;
  templateCode?: string | null;
  templateId: string;
  templateIsActive: boolean;
  templateName?: string | null;
  type: AutomationRuleType;
  updatedAt?: string | null;
}
