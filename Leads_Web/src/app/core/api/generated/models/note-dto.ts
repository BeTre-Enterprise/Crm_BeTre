/* eslint-disable */

export interface NoteDto {
  createdAt?: string;
  createdByEmail?: string | null;
  createdByName?: string | null;
  createdByUserId?: string;
  entityId?: string;
  entityType?: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal';
  id?: string;
  text?: string;
  updatedAt?: string | null;
}
