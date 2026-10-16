/* eslint-disable */

/**
 * Registers an attachment that lives outside the CRM, pointed to by externalReference. Binary content goes through /api/v1/attachments/upload, which derives the storage location on the server.
 */
export interface AttachmentMetadataCreateRequest {
  contentType: string;
  entityId: string;
  entityType: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal';
  externalReference?: string | null;
  fileName: string;
  notes?: string | null;
  sizeBytes: number;
}
