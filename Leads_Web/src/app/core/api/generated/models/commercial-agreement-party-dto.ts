/* eslint-disable */

export interface CommercialAgreementPartyDto {
  contactId?: string;

  /**
   * Copied at acceptance, not resolved on read.
   */
  contactName?: string;
  isPrimary?: boolean;
  role?: string;
}
