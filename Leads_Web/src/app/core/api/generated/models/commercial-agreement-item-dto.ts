/* eslint-disable */

import { ProposalItemNature } from '../models/proposal-item-nature';
export interface CommercialAgreementItemDto {
  consideration?: string | null;
  description?: string | null;
  id?: string;
  isIndefinite?: boolean;
  nature?: ProposalItemNature;

  /**
   * Traceability only; no value is read from the proposal item.
   */
  proposalItemId?: string;
  quantity?: number;
  recurrenceCycleCount?: number | null;
  recurrenceEndAt?: string | null;
  recurrenceFrequency?: string | null;
  recurrenceInterval?: number | null;
  recurrenceStartAt?: string | null;
  serviceCatalogCode?: string | null;
  serviceCatalogName?: string | null;
  sortOrder?: number;
  title?: string;

  /**
   * One cycle for a recurring item; zero for a non-financial one.
   */
  total?: number;
  unitPrice?: number;
}
