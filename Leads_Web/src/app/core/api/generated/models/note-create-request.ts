/* eslint-disable */

export interface NoteCreateRequest {
  entityId: string;
  entityType: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal';
  text: string;
}
