/* eslint-disable */

/**
 * The structured reason is required; the free-text detail is optional. "Why did we lose" is the question the funnel exists to answer, and free text cannot answer it.
 */
export interface MarkOpportunityLostRequest {
  lossReasonId: string;
  reason?: string | null;
}
