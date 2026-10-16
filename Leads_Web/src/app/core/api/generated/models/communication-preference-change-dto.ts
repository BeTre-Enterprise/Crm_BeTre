/* eslint-disable */

import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationPurpose } from '../models/communication-purpose';
import { CommunicationState } from '../models/communication-state';
export interface CommunicationPreferenceChangeDto {
  changedByUserId?: string | null;
  channel: CommunicationChannel;
  evidence?: string | null;
  id: string;
  legalBasis?: string | null;
  occurredAt: string;

  /**
   * Nulo no primeiro registro.
   */
  previousState?: CommunicationState | null;
  purpose?: CommunicationPurpose | null;
  source: string;
  state: CommunicationState;
}
