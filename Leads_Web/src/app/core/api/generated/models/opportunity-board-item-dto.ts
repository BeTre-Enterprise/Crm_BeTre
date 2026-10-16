/* eslint-disable */

import { OpportunityRevenueRecurrence } from '../models/opportunity-revenue-recurrence';
import { OpportunityStatus } from '../models/opportunity-status';
export interface OpportunityBoardItemDto {
  categoryId?: string | null;
  categoryName?: string | null;
  companyId?: string;
  companyName?: string | null;

  /**
   * How many days the deal has been in this stage.
   */
  daysInStage?: number;
  expectedCloseDate?: string | null;
  expectedValue?: number | null;

  /**
   * Open deal with no next conversation scheduled.
   */
  hasNoNextStep?: boolean;
  id?: string;

  /**
   * The deal passed its stage's attention window.
   */
  isStalled?: boolean;
  ownerName?: string | null;
  ownerUserId?: string | null;
  probability?: number | null;
  revenueRecurrence?: OpportunityRevenueRecurrence;
  stageId?: string;
  status?: OpportunityStatus;
  title?: string;
  updatedAt?: string | null;
}
