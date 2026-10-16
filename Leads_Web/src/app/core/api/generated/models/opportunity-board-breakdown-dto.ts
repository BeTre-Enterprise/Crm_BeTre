/* eslint-disable */

/**
 * One slice of the board — by owner or by category.
 */
export interface OpportunityBoardBreakdownDto {
  count?: number;
  expectedValueTotal?: number;
  id?: string | null;
  name?: string | null;
  weightedValueTotal?: number;
}
