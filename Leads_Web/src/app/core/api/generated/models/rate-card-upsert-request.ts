/* eslint-disable */

export interface RateCardUpsertRequest {
  currency?: string | null;
  hourlyRate: number;
  laborRoleId: string;
  notes?: string | null;
  validFrom: string;
  validTo?: string | null;
}
