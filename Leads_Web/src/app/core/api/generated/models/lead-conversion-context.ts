/* eslint-disable */

import { LeadPriority } from '../models/lead-priority';

/**
 * The commercial context that justified the relationship, carried forward so the LeadConverted emitter does not have to rebuild it with a second query — and a second query is ambiguous: it reads the lead after conversion, when its state already changed.
 * It deliberately carries no IP and no user-agent. Those are technical capture data, they sit behind leads.read-sensitive on the lead itself and every read of them is audited; repeating them here would put them on any screen showing the conversion, including the commercial timeline — which is history for the team, not forensic evidence.
 */
export interface LeadConversionContext {
  capturedAt: string;
  message?: string | null;
  pagePath?: string | null;
  pageReferrer?: string | null;
  priority: LeadPriority;
  score: number;
  service?: string | null;
  sourceText?: string | null;
  subject?: string | null;
  utmCampaign?: string | null;
  utmContent?: string | null;
  utmMedium?: string | null;
  utmSource?: string | null;
  utmTerm?: string | null;
}
