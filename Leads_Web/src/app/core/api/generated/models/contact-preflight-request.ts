/* eslint-disable */

export interface ContactPreflightRequest {

  /**
   * Required: a duplicate contact only makes sense inside the same company. The same name on two different accounts is another person until proven otherwise.
   */
  companyId: string;
  email?: string | null;
  excludeId?: string | null;
  name?: string | null;
  phone?: string | null;
  whatsApp?: string | null;
}
