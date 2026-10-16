/* eslint-disable */

/**
 * Why a proposal cannot leave the table. A list of reasons rather than a boolean: "cannot" without "why" makes whoever is operating try again sideways — change the status by hand, delete the attachment first, ask an administrator to run a DELETE.
 */
export interface ProposalHardDeleteRefusalDto {

  /**
   * What to do instead.
   */
  alternative?: string;
  blockers?: Array<string>;
  proposalId?: string;
}
