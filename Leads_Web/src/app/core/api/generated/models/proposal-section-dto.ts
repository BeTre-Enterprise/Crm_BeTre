/* eslint-disable */

export interface ProposalSectionDto {
  content?: string;
  id?: string;
  isActive?: boolean;
  sortOrder?: number;
  title?: string;
  type?: 'Text' | 'List' | 'Table' | 'RichText';
}
