/* eslint-disable */

export interface TimelineItem {
  actorEmail?: string | null;
  actorName?: string | null;
  actorUserId?: string | null;
  attachmentId?: string | null;
  channel?: string | null;
  description?: string | null;
  entityId: string;
  entityType: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal';
  eventType: string;
  id: string;
  isSensitive: boolean;
  metadata?: {
[key: string]: string | null;
};
  occurredAt: string;
  title: string;
}
