/* eslint-disable */

import { ProposalItemDto } from '../models/proposal-item-dto';
import { ProposalSectionDto } from '../models/proposal-section-dto';
import { ProposalStatus } from '../models/proposal-status';
export interface ProposalDetailsDto {
  acceptedAt?: string | null;
  adjustmentAmount?: number;
  adjustmentDescription?: string | null;
  cancelReason?: string | null;
  cancelledAt?: string | null;
  createdAt?: string;
  currency?: string;

  /**
   * Null on rows removed before the reason became required.
   */
  deleteReason?: string | null;
  deletedAt?: string | null;
  discountAmount?: number;
  discountDescription?: string | null;

  /**
   * The status that holds today, with expiry applied. `status` is what is stored; this is what the reader should believe. A proposal whose validUntil has passed stays `Sent` in the column — expiring is not a command, nobody fires it — and the API refuses to accept or reject it. Derived on read, never persisted: a stored value would need a job, and between the real expiry and the job's pass the database and the calendar would disagree.
   */
  effectiveStatus?: ProposalStatus;
  finalPrice?: number;
  grossPrice?: number;
  id?: string;

  /**
   * Out of the day-to-day lists, still in the table. Only visible with includeRemoved=true.
   */
  isDeleted?: boolean;

  /**
   * The validity ran out while the proposal was still awaiting an answer.
   */
  isExpired?: boolean;
  items?: Array<ProposalItemDto>;

  /**
   * Percentage points: 25 means 25% markup. Formula: grossPrice = totalCost * (1 + markupPercent / 100). Until Leads_API#56 this field was named percent and held a fraction, so 0.25 meant 25% — the values were converted by migration CRM052.
   */
  markupPercent?: number;
  notes?: string | null;
  opportunityId?: string;
  rejectedAt?: string | null;
  rejectedReason?: string | null;
  returnToDraftReason?: string | null;
  returnedToDraftAt?: string | null;
  rowVersion?: string;
  sections?: Array<ProposalSectionDto>;
  sentAt?: string | null;
  showInternalCosts?: boolean;
  showItemTotals?: boolean;
  showItemUnitPrices?: boolean;
  showMarkup?: boolean;
  status?: ProposalStatus;
  total?: number;
  totalCost?: number;
  updatedAt?: string | null;
  validUntil?: string | null;
  version?: number;
}
