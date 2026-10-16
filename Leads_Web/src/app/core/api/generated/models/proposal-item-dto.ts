/* eslint-disable */

import { ProposalItemNature } from '../models/proposal-item-nature';
export interface ProposalItemDto {

  /**
   * What the company receives for a NonFinancial item.
   */
  consideration?: string | null;
  description?: string | null;
  id?: string;

  /**
   * Recurring with no declared end — an open-ended contract, not missing data.
   */
  isIndefinite?: boolean;
  nature?: ProposalItemNature;
  quantity?: number;
  recurrenceCycleCount?: number | null;
  recurrenceEndAt?: string | null;
  recurrenceFrequency?: string | null;
  recurrenceInterval?: number | null;
  recurrenceStartAt?: string | null;
  serviceCatalogCode?: string | null;

  /**
   * Traceability of where the item came from — not the source of the historical content.
   */
  serviceCatalogItemId?: string | null;

  /**
   * The name recorded when the proposal was built; falls back to the current catalogue only for items predating Leads_API#62. Renaming the catalogue cannot rewrite a document the client already received.
   */
  serviceCatalogItemName?: string | null;
  title?: string;

  /**
   * One cycle for Recurring, the full amount for OneTime, zero for NonFinancial. Summing twelve months into the same figure as a one-off fee would make the proposal total mean two things at once.
   */
  total?: number;
  unitPrice?: number;
}
