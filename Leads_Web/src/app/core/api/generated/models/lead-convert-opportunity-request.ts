/* eslint-disable */

import { OpportunityRevenueRecurrence } from '../models/opportunity-revenue-recurrence';
export interface LeadConvertOpportunityRequest {
  categoryId?: string | null;
  expectedCloseDate?: string | null;
  expectedValue?: number | null;
  probability?: number | null;
  revenueRecurrence?: OpportunityRevenueRecurrence;

  /**
   * Overrides the source inherited from the lead. Exists for the legitimate case where the deal arrives through a different path than the one that brought the lead.
   */
  sourceId?: string | null;
  stageId?: string | null;
  title: string;
}
