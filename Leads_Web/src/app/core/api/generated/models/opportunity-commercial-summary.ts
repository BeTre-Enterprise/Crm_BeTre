/* eslint-disable */

/**
 * MRR, ARR, TCV and weighted forecast derived from the commercial terms. Nothing here is stored: the weighted pipeline used to be computed in the frontend, and with recurring terms every screen repeating the formula would land on a slightly different number — a divergence that only shows up at month end, when nobody can tell which was right.
 */
export interface OpportunityCommercialSummary {

  /**
   * Annualised recurrence (MRR × 12). **Not the TCV**: ARR answers "what is this contract worth per year if it continues"; TCV answers "what is it worth in total".
   */
  arr: number;

  /**
   * Null when there is no financial term, or when they do not share a currency.
   */
  currency?: string | null;

  /**
   * True when financial terms use different currencies. The totals then come back null: the sum is undefined, and zero would be a lie.
   */
  hasMixedCurrency: boolean;

  /**
   * True when a recurring term has no defined end. An open-ended contract has neither an infinite TCV nor a zero one: it has no TCV, and the report must say so instead of inventing a horizon.
   */
  isTcvIndeterminate: boolean;

  /**
   * Recurring revenue normalised to the month. A quarterly term of 3,000 contributes 1,000 — that is what "monthly" means once contracts of different periods are added up.
   */
  mrr: number;

  /**
   * Unpaid terms never enter a financial metric, but dropping them from the summary would make a pilot look like an empty deal.
   */
  nonFinancialTermCount: number;
  oneTimeTotal: number;

  /**
   * One-time charges plus recurrence over the contracted duration. Null when the duration is not finite or not known.
   */
  tcv?: number | null;
  weightedMrr?: number | null;
  weightedOneTime?: number | null;

  /**
   * Null whenever TCV or probability is null — a forecast needs both, and using the full value as one adds wishes to the funnel.
   */
  weightedTcv?: number | null;
}
