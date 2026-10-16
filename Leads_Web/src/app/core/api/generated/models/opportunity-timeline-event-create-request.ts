/* eslint-disable */

export interface OpportunityTimelineEventCreateRequest {
  attachmentId?: string | null;
  channel?: ('WhatsApp' | 'Email' | 'Phone' | 'Meeting' | 'InPerson' | 'PublicLink' | 'Other') | null;
  description?: string | null;
  metadata?: {
[key: string]: string | null;
};
  occurredAt?: string | null;
  title: string;
  type: 'Contact' | 'Message' | 'Meeting' | 'MeetingMinutes' | 'Proposal' | 'Attachment' | 'Note' | 'StageChange' | 'Other';
}
