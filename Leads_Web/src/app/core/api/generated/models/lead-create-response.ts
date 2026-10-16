/* eslint-disable */

import { LeadStatus } from '../models/lead-status';
export interface LeadCreateResponse {
  id?: string;
  receivedAt?: string;
  status?: LeadStatus;
}
