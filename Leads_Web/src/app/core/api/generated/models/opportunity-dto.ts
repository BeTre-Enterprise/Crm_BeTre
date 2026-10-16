/* eslint-disable */

import { OpportunityRevenueRecurrence } from '../models/opportunity-revenue-recurrence';
import { OpportunityStatus } from '../models/opportunity-status';
export interface OpportunityDto {
  categoryId?: string | null;
  categoryName?: string | null;
  companyId?: string;
  companyName?: string | null;
  convertedFromLeadId?: string | null;
  createdAt?: string;

  /**
   * How many days the deal has been in the current stage. Null on write responses.
   */
  daysInStage?: number | null;
  expectedCloseDate?: string | null;
  expectedValue?: number | null;

  /**
   * Open deal with no next conversation scheduled. Null on write responses.
   */
  hasNoNextStep?: boolean | null;
  id?: string;

  /**
   * The deal passed its stage's attention window. Always derived, never set by hand: a deal stops being stalled the moment someone moves it or schedules the next conversation, and a manual flag would keep saying "stalled" after that. Null on write responses.
   */
  isStalled?: boolean | null;
  lossReasonId?: string | null;
  lostAt?: string | null;
  lostReason?: string | null;
  ownerUserId?: string | null;
  primaryContactId?: string | null;
  primaryContactName?: string | null;
  probability?: number | null;
  revenueRecurrence?: OpportunityRevenueRecurrence;
  rowVersion?: string;

  /**
   * Commercial source: where the deal came from. Inherited from the lead on conversion, unless explicitly overridden.
   */
  sourceId?: string | null;
  stageId?: string;
  stageName?: string | null;

  /**
   * How many people take part in the deal. Null on write responses, for the same reason companyName is: the body of a POST/PUT is the record just written, without the aggregates the listing builds by join. The list always carries the number.
   */
  stakeholderCount?: number | null;
  status?: OpportunityStatus;
  title?: string;
  updatedAt?: string | null;
  wonAt?: string | null;
}
