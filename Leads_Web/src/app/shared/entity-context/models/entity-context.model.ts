import type {
  AttachmentMetadataCreateRequest,
  AttachmentMetadataDto,
  NoteCreateRequest,
  NoteDto,
  PagedAttachmentMetadata,
  PagedNotes,
  PagedTimelineItems,
  TimelineItem,
} from '@core/api/generated';

export type EntityContextType =
  | 'Lead'
  | 'Company'
  | 'Contact'
  | 'Opportunity'
  | 'Estimate'
  | 'Proposal';

export interface EntityContext {
  entityType: EntityContextType;
  entityId: string;
  label?: string | null;
}

export type EntityTimelineItem = TimelineItem;
export type EntityTimelinePage = PagedTimelineItems;
export interface OpportunityTimelineEventCreateRequest {
  type: string;
  title: string;
  description?: string | null;
  occurredAt?: string | null;
  channel?: string | null;
  attachmentId?: string | null;
  metadata?: Record<string, string | null> | null;
}
export type EntityNote = NoteDto;
export type EntityNotePage = PagedNotes;
export type EntityNoteCreateRequest = NoteCreateRequest;
export type EntityAttachment = AttachmentMetadataDto;
export type EntityAttachmentPage = PagedAttachmentMetadata;
export type EntityAttachmentCreateRequest = AttachmentMetadataCreateRequest;

export function contextTitle(context: EntityContext): string {
  return context.label || `${context.entityType} ${context.entityId}`;
}
