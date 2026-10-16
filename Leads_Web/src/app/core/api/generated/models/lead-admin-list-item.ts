/* eslint-disable */

import { LeadPriority } from '../models/lead-priority';
import { LeadStatus } from '../models/lead-status';
export interface LeadAdminListItem {
  company?: string | null;
  createdAt?: string;
  email?: string;
  id?: string;

  /**
   * When someone last worked this lead. Null means nobody ever did — the most urgent case in the queue, not the oldest one. Different from `updatedAt`, which also moves on a typo fix.
   */
  lastInteractionAt?: string | null;
  name?: string;

  /**
   * The next open commitment, if any. A lead untouched for two weeks with a meeting tomorrow needs nobody today.
   */
  nextActivityAt?: string | null;
  ownerUserId?: string | null;
  phone?: string | null;
  priority?: LeadPriority;

  /**
   * Derived from the data
   */
  score?: number;
  service?: string | null;
  source?: string | null;
  sourceId?: string | null;
  status?: LeadStatus;
  updatedAt?: string | null;
}
