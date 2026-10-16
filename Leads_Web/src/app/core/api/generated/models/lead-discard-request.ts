/* eslint-disable */

/**
 * The structured reason is required; the free-text detail is optional. A discard with no classified reason never reaches a report, and triage exists precisely to measure what arrives and does not qualify.
 */
export interface LeadDiscardRequest {
  disqualificationReasonId: string;
  reason?: string | null;
}
