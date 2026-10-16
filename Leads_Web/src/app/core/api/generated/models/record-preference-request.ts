/* eslint-disable */

import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationPurpose } from '../models/communication-purpose';
import { CommunicationState } from '../models/communication-state';
export interface RecordPreferenceRequest {
  channel: CommunicationChannel;
  evidence?: string | null;

  /**
   * **Obrigatoria no `OptIn`.** Uma permissao que ninguem sabe de onde veio e a primeira
   * coisa que alguem pede quando a permissao e questionada.
   */
  legalBasis?: string | null;

  /**
   * Omitido ou nulo registra a preferencia do canal inteiro.
   */
  purpose?: CommunicationPurpose | null;
  source: string;
  state: CommunicationState;
}
