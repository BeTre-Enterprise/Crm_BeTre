/* eslint-disable */

import { DimensionSliceDto } from '../models/dimension-slice-dto';
import { StageThroughputDto } from '../models/stage-throughput-dto';
export interface PipelineAnalyticsDto {
  arr: number;
  averageTicket?: number | null;
  byCategory: Array<DimensionSliceDto>;
  byOwner: Array<DimensionSliceDto>;
  bySource: Array<DimensionSliceDto>;
  from?: string | null;
  generatedAtUtc: string;
  mrr: number;
  openCount: number;
  openValue: number;
  stages: Array<StageThroughputDto>;
  tcv?: number | null;
  tcvIndeterminateCount: number;
  timeZoneId: string;
  to?: string | null;
  weightedPipeline?: number | null;
}
