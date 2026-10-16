/* eslint-disable */

/**
 * Where the business came from. Configurable on purpose: a new partner, a trade show or a campaign is a row, never a branch in the code.
 */
export interface CommercialSourceDto {

  /**
   * Stable identifier, lowercase and unaccented. Backfill, seed and integrations refer to the source through it, so the display name can change freely.
   */
  code: string;
  createdAt: string;
  description?: string | null;
  id: string;
  isActive: boolean;
  name: string;
  sortOrder: number;
  updatedAt?: string | null;
}
