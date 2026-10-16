/* eslint-disable */

import { ProposalItemRequest } from '../models/proposal-item-request';
import { ProposalSectionRequest } from '../models/proposal-section-request';
export interface ProposalUpsertRequest {
  adjustmentAmount?: number | null;
  adjustmentDescription?: string | null;
  currency?: string | null;

  /**
   * Never greater than grossPrice.
   */
  discountAmount?: number | null;
  discountDescription?: string | null;
  items?: Array<ProposalItemRequest>;

  /**
   * Percentage points: 25 means 25% markup.
   */
  markupPercent?: number | null;
  notes?: string | null;
  rowVersion?: string | null;
  sections?: Array<ProposalSectionRequest>;
  showInternalCosts?: boolean;
  showItemTotals?: boolean;
  showItemUnitPrices?: boolean;
  showMarkup?: boolean;
  validUntil?: string | null;
}
