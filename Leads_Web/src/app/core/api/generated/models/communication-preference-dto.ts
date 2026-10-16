/* eslint-disable */

import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationPurpose } from '../models/communication-purpose';
import { CommunicationState } from '../models/communication-state';
export interface CommunicationPreferenceDto {
  changedAt?: string | null;
  channel: CommunicationChannel;
  contactId: string;

  /**
   * Curta de proposito. Guardar o texto inteiro do e-mail em que alguem pediu para sair
   * seria manter mais dado pessoal do que a evidencia exige.
   */
  evidence?: string | null;
  id: string;
  legalBasis?: string | null;

  /**
   * Nulo significa "o canal inteiro", e nao "uma finalidade sem nome".
   */
  purpose?: CommunicationPurpose | null;
  recordedAt: string;
  state: CommunicationState;
}
