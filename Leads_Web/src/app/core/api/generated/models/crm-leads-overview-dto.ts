/* eslint-disable */

import { StatusCountDto } from '../models/status-count-dto';
export interface CrmLeadsOverviewDto {
  byStatus?: Array<StatusCountDto>;
  discardedInPeriod?: number;
  newInPeriod?: number;
  pendingOpen?: number;
  processedInPeriod?: number;
  total?: number;
}
