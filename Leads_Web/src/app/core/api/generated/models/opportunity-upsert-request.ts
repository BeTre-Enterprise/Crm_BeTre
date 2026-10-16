/* eslint-disable */

import { OpportunityRevenueRecurrence } from '../models/opportunity-revenue-recurrence';
export interface OpportunityUpsertRequest {
  categoryId?: string | null;
  companyId: string;
  expectedCloseDate?: string | null;
  expectedValue?: number | null;
  ownerUserId?: string | null;
  primaryContactId?: string | null;
  probability?: number | null;
  revenueRecurrence?: OpportunityRevenueRecurrence;

  /**
   * Optional optimistic concurrency token for updates.
   */
  rowVersion?: string | null;
  stageId: string;
  title: string;
}
