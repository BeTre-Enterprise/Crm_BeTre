/* eslint-disable */

import { LeadQualifyCompanyRequest } from '../models/lead-qualify-company-request';
import { LeadQualifyContactRequest } from '../models/lead-qualify-contact-request';
import { LeadQualifyOpportunityRequest } from '../models/lead-qualify-opportunity-request';
export interface LeadQualifyRequest {
  company: LeadQualifyCompanyRequest;
  contact: LeadQualifyContactRequest;
  opportunity: LeadQualifyOpportunityRequest;
  ownerUserId?: string | null;
}
