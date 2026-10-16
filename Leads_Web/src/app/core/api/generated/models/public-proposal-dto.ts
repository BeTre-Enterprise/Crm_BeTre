/* eslint-disable */

import { ProposalStatus } from '../models/proposal-status';
import { PublicProposalItemDto } from '../models/public-proposal-item-dto';
import { PublicProposalSectionDto } from '../models/public-proposal-section-dto';

/**
 * The minimum needed to render and decide. There is no opportunityId, proposalId, owner, internal cost or markup: a public endpoint does not hand out internal identifiers, and a commercial document does not show the sender's margin.
 */
export interface PublicProposalDto {

  /**
   * False once expired or already decided.
   */
  canDecide?: boolean;
  companyName?: string;
  currency?: string;
  finalPrice?: number;
  isExpired?: boolean;
  items?: Array<PublicProposalItemDto>;
  notes?: string | null;
  sections?: Array<PublicProposalSectionDto>;
  showItemTotals?: boolean;
  showItemUnitPrices?: boolean;
  status?: ProposalStatus;
  validUntil?: string | null;
  version?: number;
}
