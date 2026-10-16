/* eslint-disable */

export interface LeadScoreComponentDto {

  /**
   * Stable key of the scoring dimension.
   */
  component: string;

  /**
   * Ceiling of this dimension; without it "12 points" says nothing.
   */
  maxPoints: number;
  points: number;

  /**
   * The sentence that explains the number.
   */
  reason: string;
}
