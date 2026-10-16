/* eslint-disable */

import { OpportunityTermCounterpart } from '../models/opportunity-term-counterpart';
import { OpportunityTermFrequency } from '../models/opportunity-term-frequency';
import { OpportunityTermNature } from '../models/opportunity-term-nature';

/**
 * One body for the three natures, not three endpoints: whoever edits a term changes its nature often ("the setup actually became a monthly fee"), and three routes would force deleting and recreating — losing the order and the id the proposal refers to. Which fields each nature requires is the domain's call, and it fails loudly and explains.
 */
export interface OpportunityTermUpsertRequest {
  amount?: number | null;
  counterpart?: OpportunityTermCounterpart | null;
  currency?: string | null;
  cycleCount?: number | null;
  description?: string | null;
  endDate?: string | null;
  frequency?: OpportunityTermFrequency | null;
  intervalMonths?: number | null;
  isIndefinite?: boolean;
  label: string;
  nature: OpportunityTermNature;
  sortOrder?: number;
  startDate?: string | null;
}
