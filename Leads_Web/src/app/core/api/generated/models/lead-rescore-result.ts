/* eslint-disable */

export interface LeadRescoreResult {

  /**
   * Still on an older rules version; call again if not zero.
   */
  remaining: number;
  rescored: number;
  version: number;
}
