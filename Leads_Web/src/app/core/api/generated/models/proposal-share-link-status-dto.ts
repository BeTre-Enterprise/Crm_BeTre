/* eslint-disable */

export interface ProposalShareLinkStatusDto {
  createdAt?: string;
  decidedAt?: string | null;
  decidedByEmail?: string | null;
  decidedByName?: string | null;
  decision?: 'Accepted' | 'Rejected' | 'null';
  decisionComment?: string | null;
  expiresAt?: string;
  isOpen?: boolean;
  lastViewedAt?: string | null;
  proposalId?: string;
  revokedAt?: string | null;
  revokedReason?: string | null;
  viewCount?: number;
}
