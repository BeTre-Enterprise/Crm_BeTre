/* eslint-disable */

export interface OpportunityTimelineEventDto {
  attachmentId?: string | null;
  authorEmail?: string | null;
  authorName?: string | null;
  authorUserId?: string;
  channel?: string | null;
  createdAt?: string;
  description?: string | null;
  id?: string;
  metadata?: {
[key: string]: string | null;
};
  occurredAt?: string;
  opportunityId?: string;
  title?: string;
  type?: string;
}
