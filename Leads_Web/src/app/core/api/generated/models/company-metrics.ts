/* eslint-disable */

export interface CompanyMetrics {
  attachmentCount: number;
  contactCount: number;

  /**
   * Null means nobody ever worked this account — different from "long ago".
   */
  lastInteractionAt?: string | null;
  lostOpportunityCount: number;
  nextActivityAt?: string | null;
  noteCount: number;
  openActivityCount: number;
  openOpportunityCount: number;
  openOpportunityValue: number;
  overdueActivityCount: number;
  wonOpportunityCount: number;
  wonOpportunityValue: number;
}
