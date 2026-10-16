/* eslint-disable */

export interface CompanyUpsertRequest {
  cnpj?: string | null;
  industry?: string | null;
  name: string;
  notes?: string | null;
  ownerUserId?: string | null;

  /**
   * Optional optimistic concurrency token for updates.
   */
  rowVersion?: string | null;
  sizeRange?: string | null;
  tradeName?: string | null;
  website?: string | null;
}
