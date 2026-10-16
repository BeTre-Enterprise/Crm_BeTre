/* eslint-disable */

export interface ProposalCancelRequest {

  /**
   * Why the proposal was withdrawn. Required: pulling a proposal back without saying why leaves the next conversation with the client without context.
   */
  reason: string;
}
