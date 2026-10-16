/* eslint-disable */

export interface AttachmentMetadataDto {

  /**
   * Lowercase hex SHA-256 of the stored content.
   */
  checksum?: string | null;
  contentType?: string;
  createdAt?: string;
  entityId?: string;
  entityType?: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal';
  externalReference?: string | null;
  fileName?: string;

  /**
   * Whether there is downloadable content for this attachment.
   */
  hasContent?: boolean;
  id?: string;
  notes?: string | null;
  sizeBytes?: number;
  uploadedByEmail?: string | null;
  uploadedByName?: string | null;
  uploadedByUserId?: string;
}
