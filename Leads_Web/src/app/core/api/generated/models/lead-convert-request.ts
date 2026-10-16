/* eslint-disable */

import { LeadConvertOpportunityRequest } from '../models/lead-convert-opportunity-request';
import { LeadQualifyCompanyRequest } from '../models/lead-qualify-company-request';
import { LeadQualifyContactRequest } from '../models/lead-qualify-contact-request';
export interface LeadConvertRequest {
  company: LeadQualifyCompanyRequest;
  contact: LeadQualifyContactRequest;

  /**
   * When false, converts without opening an opportunity. The lead is just as converted and just as traceable; it simply does not enter the funnel.
   */
  createOpportunity?: boolean;

  /**
   * Required when createOpportunity is true, and refused when it is false — sending terms for an opportunity that will not exist would silently discard data someone typed on purpose.
   */
  opportunity?: LeadConvertOpportunityRequest | null;
  ownerUserId?: string | null;
}
