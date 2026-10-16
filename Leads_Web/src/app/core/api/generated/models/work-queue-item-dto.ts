/* eslint-disable */

import { WorkQueueEntityKind } from '../models/work-queue-entity-kind';
import { WorkQueueItemType } from '../models/work-queue-item-type';
import { WorkQueueSeverity } from '../models/work-queue-severity';
export interface WorkQueueItemDto {

  /**
   * Front-end route that resolves the item.
   */
  actionUrl?: string;
  ageDays?: number | null;
  companyId?: string | null;
  companyName?: string | null;
  contactId?: string | null;
  contactName?: string | null;
  dueAt?: string | null;
  entityId?: string;
  entityKind?: WorkQueueEntityKind;

  /**
   * Stable identity: `{kind}:{entityId}`.
   */
  id?: string;
  leadId?: string | null;
  leadName?: string | null;
  opportunityId?: string | null;
  opportunityTitle?: string | null;

  /**
   * Null when the item is not late.
   */
  overdueDays?: number | null;

  /**
   * Position as a number, so the ordering is auditable. `severity * 1000 + urgencyDays`, with urgency clamped so it can never invade the block above.
   */
  rank?: number;

  /**
   * Why the item is here
   */
  reason?: string;
  severity?: WorkQueueSeverity;
  title?: string;
  type?: WorkQueueItemType;
}
