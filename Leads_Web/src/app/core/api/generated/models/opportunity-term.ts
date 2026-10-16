/* eslint-disable */

import { OpportunityTermCounterpart } from '../models/opportunity-term-counterpart';
import { OpportunityTermFrequency } from '../models/opportunity-term-frequency';
import { OpportunityTermNature } from '../models/opportunity-term-nature';
export interface OpportunityTerm {

  /**
   * Always null when the nature is NonFinancial — zero there would read as zero revenue, which is another thing.
   */
  amount?: number | null;
  counterpart?: OpportunityTermCounterpart | null;
  createdAt: string;
  currency?: string | null;
  cycleCount?: number | null;
  description?: string | null;
  endDate?: string | null;
  frequency?: OpportunityTermFrequency | null;
  id: string;
  intervalMonths?: number | null;

  /**
   * Contract with no defined end — it renews until someone ends it.
   */
  isIndefinite: boolean;

  /**
   * What the term is called in the commercial conversation ("Setup", "Monthly fee").
   */
  label: string;
  nature: OpportunityTermNature;
  opportunityId: string;

  /**
   * Months between two charges, resolved by the domain so the screen, the proposal and the forecast agree. Null when the term does not repeat.
   */
  periodInMonths?: number | null;
  sortOrder: number;
  startDate?: string | null;
  updatedAt?: string | null;
}
