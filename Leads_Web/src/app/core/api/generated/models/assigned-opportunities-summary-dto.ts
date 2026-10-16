/* eslint-disable */

import { StageCountDto } from '../models/stage-count-dto';
export interface AssignedOpportunitiesSummaryDto {
  byStage?: Array<StageCountDto>;
  open?: number;
  openValue?: number;
}
