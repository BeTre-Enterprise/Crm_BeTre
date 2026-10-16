/* eslint-disable */

export interface ProposalVersionSummaryDto {
  acceptedAt?: string | null;
  cancelReason?: string | null;
  cancelledAt?: string | null;
  createdAt?: string;
  currency?: string;
  derivedFromProposalId?: string | null;

  /**
   * The status that holds today, with expiry applied. `status` is what is stored; this is what the reader should believe. A proposal whose validUntil has passed stays `Sent` in the column — expiring is not a command, nobody fires it — and the API refuses to accept or reject it. Derived on read, never persisted: a stored value would need a job, and between the real expiry and the job's pass the database and the calendar would disagree.
   */
  effectiveStatus?: string;
  finalPrice?: number;
  id?: string;
  rejectedAt?: string | null;
  rejectedReason?: string | null;
  revisionReason?: string | null;
  sentAt?: string | null;
  status?: string;
  validUntil?: string | null;
  version?: number;
}
