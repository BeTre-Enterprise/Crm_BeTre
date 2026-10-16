/* eslint-disable */

import { LeadPriority } from '../models/lead-priority';
import { LeadStatus } from '../models/lead-status';
export interface LeadAdminDetails {
  captchaProvider?: string | null;
  captchaScore?: number | null;

  /**
   * Returned only for Admin when includeSensitive=true.
   */
  clientIp?: string | null;

  /**
   * Returned only for Admin when includeSensitive=true.
   */
  clientUserAgent?: string | null;
  company?: string | null;
  consentAccepted?: boolean;
  consentTimestamp?: string | null;
  consentVersion?: string | null;
  convertedCompanyId?: string | null;
  convertedContactId?: string | null;
  convertedOpportunityId?: string | null;
  createdAt?: string;
  discardReason?: string | null;
  email?: string;
  id?: string;
  lang?: string | null;
  message?: string;
  name?: string;
  ownerUserId?: string | null;
  pagePath?: string | null;
  pageReferrer?: string | null;
  phone?: string | null;
  priority?: LeadPriority;
  qualifiedAt?: string | null;
  qualifiedByUserId?: string | null;
  rowVersion?: string | null;
  score?: number;
  scoreUpdatedAt?: string | null;

  /**
   * Rules version behind the stored score; 0 means never scored.
   */
  scoreVersion?: number;
  service?: string | null;
  source?: string | null;
  sourceId?: string | null;
  spamScore?: number | null;
  status?: LeadStatus;
  subject?: string | null;
  updatedAt?: string | null;
  utmCampaign?: string | null;
  utmContent?: string | null;
  utmMedium?: string | null;
  utmSource?: string | null;
  utmTerm?: string | null;
}
