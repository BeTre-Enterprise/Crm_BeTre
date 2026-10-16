/* eslint-disable */

export interface OpportunityBoardMetricsDto {

  /**
   * Annualised recurrence (MRR × 12). Not the TCV.
   */
  arrTotal?: number;
  averageProbability?: number | null;
  count?: number;
  expectedValueTotal?: number;
  indeterminateTcvCount?: number;

  /**
   * Monthly recurring revenue, from the official commercial-terms calculator.
   */
  mrrTotal?: number;
  stalledCount?: number;

  /**
   * Sum of the TCV of deals whose contract has a known end. Open-ended contracts are left out — they have no TCV — and indeterminateTcvCount says how many, so a column never shows a total that silently omits contracts.
   */
  tcvTotal?: number;

  /**
   * Value weighted by probability, summed on the server.
   */
  weightedValueTotal?: number;
  withoutNextStepCount?: number;
}
