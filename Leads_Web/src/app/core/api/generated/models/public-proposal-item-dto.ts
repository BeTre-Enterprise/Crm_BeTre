/* eslint-disable */

import { ProposalItemNature } from '../models/proposal-item-nature';
export interface PublicProposalItemDto {
  consideration?: string | null;
  description?: string | null;
  isIndefinite?: boolean;
  nature?: ProposalItemNature;
  quantity?: number;
  recurrenceCycleCount?: number | null;
  recurrenceFrequency?: string | null;
  recurrenceInterval?: number | null;
  title?: string;
  total?: number;
  unitPrice?: number;
}
