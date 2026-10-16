/* eslint-disable */

import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationDenialReason } from '../models/communication-denial-reason';
import { CommunicationPurpose } from '../models/communication-purpose';
export interface CommunicationDecisionDto {
  allowed: boolean;
  channel: CommunicationChannel;
  contactId: string;
  purpose: CommunicationPurpose;
  reason: CommunicationDenialReason;
}
