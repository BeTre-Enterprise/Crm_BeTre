/* eslint-disable */

import { OpportunityBoardBreakdownDto } from '../models/opportunity-board-breakdown-dto';
export interface OpportunityBoardSummaryDto {
  arrTotal?: number;
  byCategory?: Array<OpportunityBoardBreakdownDto>;
  byOwner?: Array<OpportunityBoardBreakdownDto>;
  expectedValueTotal?: number;
  indeterminateTcvCount?: number;
  mrrTotal?: number;
  stalledCount?: number;
  tcvTotal?: number;
  totalCount?: number;
  weightedValueTotal?: number;
  withoutNextStepCount?: number;
}
