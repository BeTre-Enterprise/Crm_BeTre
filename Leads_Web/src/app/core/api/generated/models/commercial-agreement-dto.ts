/* eslint-disable */

import { CommercialAgreementItemDto } from '../models/commercial-agreement-item-dto';
import { CommercialAgreementPartyDto } from '../models/commercial-agreement-party-dto';

/**
 * The accepted commercial condition, frozen at acceptance. No field is resolved on read: names, values and terms were copied once, which is why it answers the same thing today and a year from now, even if the company is renamed, the catalog reprices and the opportunity is edited.
 */
export interface CommercialAgreementDto {
  acceptanceContext?: string | null;
  acceptanceMethod?: 'RecordedInternally' | 'PublicLink';
  acceptedAt?: string;
  adjustmentAmount?: number;
  adjustmentDescription?: string | null;
  companyId?: string;
  companyName?: string;
  createdAt?: string;
  currency?: string;
  discountAmount?: number;
  discountDescription?: string | null;
  finalPrice?: number;
  grossPrice?: number;
  id?: string;
  items?: Array<CommercialAgreementItemDto>;
  legalDocumentAttachedAt?: string | null;
  legalDocumentAttachmentId?: string | null;
  markupPercent?: number;
  notes?: string | null;
  oneTimeTotal?: number;
  opportunityId?: string;
  ownerName?: string | null;
  ownerUserId?: string | null;
  parties?: Array<CommercialAgreementPartyDto>;
  proposalId?: string;
  proposalIdentityId?: string;

  /**
   * Per cycle. Summing the cycles of an open-ended recurring item would produce a number with no meaning.
   */
  recurringTotalPerCycle?: number;
  totalCost?: number;
  validUntil?: string | null;
  versionNumber?: number;
}
