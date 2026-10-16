/* eslint-disable */

import { LeadAdminListItem } from '../models/lead-admin-list-item';
export interface PagedLeadAdminList {
  items?: Array<LeadAdminListItem>;
  page?: number;
  pageSize?: number;
  total?: number;
}
