/* eslint-disable */

import { OpportunityCompany } from '../models/opportunity-company';
import { OpportunityMetrics } from '../models/opportunity-metrics';
import { OpportunityStageStep } from '../models/opportunity-stage-step';
import { OpportunityTerm } from '../models/opportunity-term';
import { OverviewActivity } from '../models/overview-activity';
import { OverviewContact } from '../models/overview-contact';
import { OverviewEstimate } from '../models/overview-estimate';
import { OverviewLead } from '../models/overview-lead';
import { OverviewPerson } from '../models/overview-person';
import { OverviewProposal } from '../models/overview-proposal';
export interface OpportunityOverview {
  categoryId?: string | null;
  categoryName?: string | null;
  company: OpportunityCompany;
  createdAt: string;
  estimates: Array<OverviewEstimate>;
  expectedCloseDate?: string | null;
  expectedValue?: number | null;
  id: string;
  involvedContacts: Array<OverviewContact>;
  leads: Array<OverviewLead>;
  lossReasonId?: string | null;
  lossReasonName?: string | null;
  lostAt?: string | null;
  lostReason?: string | null;
  metrics: OpportunityMetrics;
  owner?: OverviewPerson | null;
  primaryContact?: OverviewContact | null;
  probability?: number | null;
  proposals: Array<OverviewProposal>;
  revenueRecurrence: string;
  sourceId?: string | null;
  sourceName?: string | null;
  stageHistory: Array<OpportunityStageStep>;
  stageId: string;
  stageName?: string | null;
  status: string;

  /**
   * The commercial terms as agreed: setup, monthly fee, unpaid pilot. They come whole, not summarised into one number — which one is the setup and which is the monthly fee is exactly what expectedValue could never say.
   */
  terms: Array<OpportunityTerm>;
  title: string;
  upcomingActivities: Array<OverviewActivity>;
  updatedAt?: string | null;

  /**
   * Null when value or probability is missing — a forecast is not a wish.
   */
  weightedValue?: number | null;
  wonAt?: string | null;
}
