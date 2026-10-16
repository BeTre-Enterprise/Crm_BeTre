/* eslint-disable */

import { ProposalStatus } from '../models/proposal-status';
export interface ProposalDto {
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
  markupPercent?: number;
  notes?: string | null;
  opportunityId?: string;
  rejectedAt?: string | null;
  rejectedReason?: string | null;
  returnToDraftReason?: string | null;
  returnedToDraftAt?: string | null;
  rowVersion?: string;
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
