/* eslint-disable */

export interface LeadAdminUpsertRequest {

  /**
   * Confirms the suggested duplicate was seen and judged a false positive. A lead with the same e-mail does not block on purpose — the customer who writes again three months later is a legitimate lead — so what gets recorded is the decision, and who made it.
   */
  acknowledgedDuplicateOf?: string | null;
  company?: string | null;
  consentAccepted: boolean;
  consentVersion?: string | null;
  email: string;
  lang?: string | null;
  message: string;
  name: string;
  ownerUserId?: string | null;
  pagePath?: string | null;
  pageReferrer?: string | null;
  phone?: string | null;

  /**
   * Optional optimistic concurrency token for updates.
   */
  rowVersion?: string | null;
  service?: string | null;
  source?: string | null;

  /**
   * Structured commercial source. Must exist and be active; an inactive source still explains the past but is not offered for new classification.
   */
  sourceId?: string | null;
  subject?: string | null;
  utmCampaign?: string | null;
  utmContent?: string | null;
  utmMedium?: string | null;
  utmSource?: string | null;
  utmTerm?: string | null;
}
