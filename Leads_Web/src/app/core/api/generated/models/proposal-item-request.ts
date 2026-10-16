/* eslint-disable */

import { NonFinancialConsideration } from '../models/non-financial-consideration';
import { ProposalItemNature } from '../models/proposal-item-nature';
export interface ProposalItemRequest {

  /**
   * Required for NonFinancial items.
   */
  consideration?: NonFinancialConsideration | null;

  /**
   * Required for NonFinancial items — it is where the exchange is described.
   */
  description?: string | null;

  /**
   * Absent means OneTime, which is what every item was before Leads_API#62.
   */
  nature?: ProposalItemNature | null;

  /**
   * Required above zero except for NonFinancial, where no charge is not a charge of zero.
   */
  quantity?: number;

  /**
   * End by number of cycles. Mutually exclusive with recurrenceEndAt.
   */
  recurrenceCycleCount?: number | null;

  /**
   * End by date. Mutually exclusive with recurrenceCycleCount; neither means indefinite.
   */
  recurrenceEndAt?: string | null;

  /**
   * Required for Recurring. Same vocabulary as the opportunity's revenue recurrence.
   */
  recurrenceFrequency?: 'Daily' | 'Weekly' | 'Monthly' | 'Quarterly' | 'SemiAnnual' | 'Annual' | 'null';

  /**
   * Every N occurrences of the frequency. 2 with Monthly is bimonthly.
   */
  recurrenceInterval?: number | null;
  recurrenceStartAt?: string | null;
  serviceCatalogItemId?: string | null;
  title: string;
  unitPrice?: number;
}
