/* eslint-disable */

import { OpportunityDto } from '../models/opportunity-dto';
export interface PagedOpportunityList {
  items?: Array<OpportunityDto>;
  page?: number;
  pageSize?: number;
  total?: number;
}
