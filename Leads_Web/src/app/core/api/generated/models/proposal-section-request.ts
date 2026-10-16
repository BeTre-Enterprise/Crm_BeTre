/* eslint-disable */

export interface ProposalSectionRequest {
  content: string;
  isActive?: boolean;
  sortOrder: number;
  title: string;
  type?: 'Text' | 'List' | 'Table' | 'RichText';
}
