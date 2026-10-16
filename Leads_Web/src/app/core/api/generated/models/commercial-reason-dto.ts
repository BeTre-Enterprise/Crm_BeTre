/* eslint-disable */

/**
 * Why an opportunity was lost, or why a lead was disqualified. Two separate catalogues on purpose: "no budget" for a lead that never reached a quote is not the same commercial answer as for a deal that received a proposal.
 */
export interface CommercialReasonDto {

  /**
   * Stable identifier, lowercase and unaccented. Does not change after creation.
   */
  code: string;
  createdAt: string;
  description?: string | null;
  id: string;
  isActive: boolean;
  name: string;
  sortOrder: number;
  updatedAt?: string | null;
}
