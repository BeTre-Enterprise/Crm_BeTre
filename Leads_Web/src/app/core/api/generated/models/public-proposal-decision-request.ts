/* eslint-disable */

export interface PublicProposalDecisionRequest {

  /**
   * Required when declining.
   */
  comment?: string | null;
  email: string;
  name: string;
}
