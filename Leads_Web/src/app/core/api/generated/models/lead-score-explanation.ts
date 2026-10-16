/* eslint-disable */

import { LeadScoreComponentDto } from '../models/lead-score-component-dto';

/**
 * The score opened field by field. A number without an explanation is a guess wearing the clothes of a measurement: whoever disagrees has nothing to argue with, and whoever agrees does not know what to change.
 */
export interface LeadScoreExplanation {
  calculatedAt?: string | null;
  components: Array<LeadScoreComponentDto>;
  leadId: string;
  maxTotal: number;
  total: number;

  /**
   * Rules version that produced the stored score.
   */
  version: number;
}
