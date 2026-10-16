/* eslint-disable */

export interface LeadPreflightRequest {
  company?: string | null;
  email?: string | null;

  /**
   * The record itself, when editing. Null when creating.
   */
  excludeId?: string | null;
  name?: string | null;
  phone?: string | null;
}
