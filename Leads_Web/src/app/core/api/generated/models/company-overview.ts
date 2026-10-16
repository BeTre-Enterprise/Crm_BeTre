/* eslint-disable */

import { CompanyMetrics } from '../models/company-metrics';
import { OverviewActivity } from '../models/overview-activity';
import { OverviewContact } from '../models/overview-contact';
import { OverviewEstimate } from '../models/overview-estimate';
import { OverviewLead } from '../models/overview-lead';
import { OverviewOpportunity } from '../models/overview-opportunity';
import { OverviewPerson } from '../models/overview-person';
import { OverviewProposal } from '../models/overview-proposal';
export interface CompanyOverview {
  closedOpportunities: Array<OverviewOpportunity>;
  cnpj?: string | null;
  contacts: Array<OverviewContact>;
  createdAt: string;
  id: string;
  industry?: string | null;
  isArchived: boolean;
  leads: Array<OverviewLead>;
  metrics: CompanyMetrics;
  name: string;
  notes?: string | null;
  openOpportunities: Array<OverviewOpportunity>;
  owner?: OverviewPerson | null;
  recentEstimates: Array<OverviewEstimate>;
  recentProposals: Array<OverviewProposal>;
  sizeRange?: string | null;
  tradeName?: string | null;
  upcomingActivities: Array<OverviewActivity>;
  updatedAt?: string | null;
  website?: string | null;
}
