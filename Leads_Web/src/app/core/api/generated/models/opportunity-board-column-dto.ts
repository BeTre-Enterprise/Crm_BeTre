/* eslint-disable */

import { OpportunityBoardItemDto } from '../models/opportunity-board-item-dto';
import { OpportunityBoardMetricsDto } from '../models/opportunity-board-metrics-dto';
export interface OpportunityBoardColumnDto {

  /**
   * The cards returned, capped by columnLimit.
   */
  items?: Array<OpportunityBoardItemDto>;
  metrics?: OpportunityBoardMetricsDto;
  sortOrder?: number;
  stageDescription?: string | null;
  stageId?: string;
  stageName?: string;

  /**
   * How many deals the column has in total, regardless of the card limit.
   */
  totalCount?: number;
}
