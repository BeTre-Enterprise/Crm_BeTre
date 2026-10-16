/* eslint-disable */

import { StageCountDto } from '../models/stage-count-dto';
import { StatusCountDto } from '../models/status-count-dto';
export interface CrmOpportunitiesOverviewDto {
  byStage?: Array<StageCountDto>;
  byStatus?: Array<StatusCountDto>;
  lostInPeriod?: number;
  openValueTotal?: number;
  totalOpen?: number;
  wonInPeriod?: number;
}
