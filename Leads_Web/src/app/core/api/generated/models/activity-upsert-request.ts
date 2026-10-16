/* eslint-disable */

import { ActivityPriority } from '../models/activity-priority';
import { ActivityRecurrence } from '../models/activity-recurrence';
import { ActivityType } from '../models/activity-type';
export interface ActivityUpsertRequest {
  body?: string | null;
  companyId?: string | null;
  contactId?: string | null;

  /**
   * Free label for the type. Filtering and reporting still use `type`.
   */
  customLabel?: string | null;
  dueAt?: string | null;

  /**
   * Must not be earlier than `startAt`.
   */
  endAt?: string | null;
  isAllDay?: boolean;
  leadId?: string | null;
  occurredAt?: string | null;
  opportunityId?: string | null;
  ownerUserId?: string | null;
  priority?: ActivityPriority;
  recurrence?: ActivityRecurrence;
  recurrenceInterval?: number;
  recurrenceUntil?: string | null;

  /**
   * Optional optimistic concurrency token for updates.
   */
  rowVersion?: string | null;
  startAt?: string | null;
  subject: string;

  /**
   * IANA id of the agreed clock (for example `America/Sao_Paulo`). Instants are stored in UTC; null means the operation default.
   */
  timeZoneId?: string | null;
  type: ActivityType;
}
