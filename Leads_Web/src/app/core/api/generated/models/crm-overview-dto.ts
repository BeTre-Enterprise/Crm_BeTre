/* eslint-disable */

import { CrmActivitiesOverviewDto } from '../models/crm-activities-overview-dto';
import { CrmEstimatesOverviewDto } from '../models/crm-estimates-overview-dto';
import { CrmLeadsOverviewDto } from '../models/crm-leads-overview-dto';
import { CrmOpportunitiesOverviewDto } from '../models/crm-opportunities-overview-dto';
import { CrmProposalsOverviewDto } from '../models/crm-proposals-overview-dto';
export interface CrmOverviewDto {
  activities?: CrmActivitiesOverviewDto;
  estimates?: CrmEstimatesOverviewDto;
  from?: string | null;
  generatedAtUtc?: string;
  leads?: CrmLeadsOverviewDto;
  opportunities?: CrmOpportunitiesOverviewDto;
  ownerId?: string | null;
  proposals?: CrmProposalsOverviewDto;
  to?: string | null;
}
