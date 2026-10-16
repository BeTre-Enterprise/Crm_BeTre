/* eslint-disable */

/**
 * The only time the raw token is returned. It is stored nowhere afterwards.
 */
export interface ProposalShareLinkCreatedDto {
  createdAt?: string;
  expiresAt?: string;
  token?: string;

  /**
   * Points at the Frontend: whoever opens it is a person with a browser.
   */
  url?: string;
}
