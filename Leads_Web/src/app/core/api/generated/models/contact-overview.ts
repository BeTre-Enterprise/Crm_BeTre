/* eslint-disable */

import { ContactCompany } from '../models/contact-company';
import { ContactMetrics } from '../models/contact-metrics';
import { OverviewActivity } from '../models/overview-activity';
import { OverviewLead } from '../models/overview-lead';
import { OverviewOpportunity } from '../models/overview-opportunity';
import { OverviewPerson } from '../models/overview-person';
export interface ContactOverview {
  closedOpportunities: Array<OverviewOpportunity>;
  company: ContactCompany;
  createdAt: string;
  email?: string | null;
  id: string;
  isPrimary: boolean;
  leads: Array<OverviewLead>;
  metrics: ContactMetrics;
  name: string;
  notes?: string | null;
  openOpportunities: Array<OverviewOpportunity>;
  owner?: OverviewPerson | null;
  phone?: string | null;
  title?: string | null;
  upcomingActivities: Array<OverviewActivity>;
  updatedAt?: string | null;
  whatsApp?: string | null;
}
