/* eslint-disable */

import { ClientDto } from '../models/client-dto';
import { PageDto } from '../models/page-dto';
export interface LeadCreateRequest {
  captchaToken: string;
  client?: ClientDto | null;
  company?: string | null;
  consentAccepted: boolean;
  consentVersion?: string | null;
  email: string;
  lang?: string | null;
  message: string;
  name: string;
  page?: PageDto | null;
  phone?: string | null;
  service?: string | null;
  source?: string | null;
  subject?: string | null;
  utmCampaign?: string | null;
  utmContent?: string | null;
  utmMedium?: string | null;
  utmSource?: string | null;
  utmTerm?: string | null;
}
