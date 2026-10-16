/* eslint-disable */

import { RelatedEntityDto } from '../models/related-entity-dto';
export interface DataSubjectEntityDto {
  createdAt?: string;
  entityType?: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Activity';
  id?: string;
  personalFields?: {
[key: string]: string | null;
};
  relatedEntities?: Array<RelatedEntityDto>;
  updatedAt?: string | null;
}
