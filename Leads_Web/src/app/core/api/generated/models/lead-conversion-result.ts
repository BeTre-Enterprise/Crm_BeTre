/* eslint-disable */

import { LeadConversionContext } from '../models/lead-conversion-context';
export interface LeadConversionResult {
  companyCreated: boolean;
  companyId: string;
  contactCreated: boolean;
  contactId: string;
  context?: LeadConversionContext | null;
  convertedAt: string;
  convertedByUserId?: string;
  leadId: string;

  /**
   * Null when converted without an opportunity. Telling "did not create" apart from "created and lost the id" is what lets the case be reopened later.
   */
  opportunityId?: string | null;
  ownerUserId?: string | null;
  sourceId?: string | null;
  status: string;
}
