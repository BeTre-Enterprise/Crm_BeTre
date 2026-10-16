/* eslint-disable */

export interface ProposalRejectRequest {

  /**
   * Loss reason applied to the opportunity when markOpportunityAsLost is true. Optional: without it the loss is recorded as "Proposta recusada", which is what actually happened — not "Outro", which would discard the information.
   */
  lossReasonId?: string | null;
  markOpportunityAsLost?: boolean;
  reason: string;
}
