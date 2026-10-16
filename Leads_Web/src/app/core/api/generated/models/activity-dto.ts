/* eslint-disable */

import { ActivityOutcome } from '../models/activity-outcome';
import { ActivityPriority } from '../models/activity-priority';
import { ActivityRecurrence } from '../models/activity-recurrence';
import { ActivityStatus } from '../models/activity-status';
import { ActivityType } from '../models/activity-type';
export interface ActivityDto {
  body?: string | null;
  cancellationReason?: string | null;
  cancelledAt?: string | null;
  companyId?: string | null;
  companyName?: string | null;
  completedAt?: string | null;
  completedByName?: string | null;
  completedByUserId?: string | null;
  contactId?: string | null;
  contactName?: string | null;
  createdAt?: string;
  customLabel?: string | null;
  dueAt?: string | null;
  endAt?: string | null;
  id?: string;
  isAllDay?: boolean;
  leadId?: string | null;
  leadName?: string | null;

  /**
   * When this activity repeats, derived from the rule. Nothing is written ahead of time — the next occurrence is created when this one is completed.
   */
  nextOccurrenceAt?: string | null;
  occurredAt?: string | null;
  opportunityId?: string | null;
  opportunityTitle?: string | null;
  outcome?: ActivityOutcome;
  outcomeNotes?: string | null;
  ownerName?: string | null;
  ownerUserId?: string | null;
  priority?: ActivityPriority;
  recurrence?: ActivityRecurrence;
  recurrenceInterval?: number;
  recurrenceUntil?: string | null;
  rowVersion?: string | null;
  seriesId?: string | null;
  seriesSequence?: number;
  startAt?: string | null;
  status?: ActivityStatus;
  subject?: string;
  timeZoneId?: string | null;
  type?: ActivityType;
  updatedAt?: string | null;
}
