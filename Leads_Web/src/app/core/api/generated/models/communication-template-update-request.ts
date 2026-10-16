/* eslint-disable */

import { CommunicationChannel } from '../models/communication-channel';
import { CommunicationPurpose } from '../models/communication-purpose';
import { CommunicationTemplateCategory } from '../models/communication-template-category';
export interface CommunicationTemplateUpdateRequest {
  category: CommunicationTemplateCategory;
  channel: CommunicationChannel;
  name: string;
  purpose: CommunicationPurpose;
}
