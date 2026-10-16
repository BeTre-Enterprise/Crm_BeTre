/* eslint-disable */

import { OpportunityBoardColumnDto } from '../models/opportunity-board-column-dto';
import { OpportunityBoardSummaryDto } from '../models/opportunity-board-summary-dto';
export interface OpportunityBoardDto {
  columns?: Array<OpportunityBoardColumnDto>;
  summary?: OpportunityBoardSummaryDto;
}
