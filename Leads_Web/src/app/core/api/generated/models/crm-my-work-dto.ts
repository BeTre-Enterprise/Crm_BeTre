/* eslint-disable */

import { AssignedLeadsSummaryDto } from '../models/assigned-leads-summary-dto';
import { AssignedOpportunitiesSummaryDto } from '../models/assigned-opportunities-summary-dto';
import { AttentionItemDto } from '../models/attention-item-dto';
import { MyActivitiesSummaryDto } from '../models/my-activities-summary-dto';
import { MyEstimatesSummaryDto } from '../models/my-estimates-summary-dto';
import { MyProposalsSummaryDto } from '../models/my-proposals-summary-dto';
export interface CrmMyWorkDto {
  assignedLeads?: AssignedLeadsSummaryDto;
  assignedOpportunities?: AssignedOpportunitiesSummaryDto;
  attention?: Array<AttentionItemDto>;
  from?: string | null;
  generatedAtUtc?: string;
  myActivities?: MyActivitiesSummaryDto;
  myEstimates?: MyEstimatesSummaryDto;
  myProposals?: MyProposalsSummaryDto;
  ownerId?: string;
  to?: string | null;
}
