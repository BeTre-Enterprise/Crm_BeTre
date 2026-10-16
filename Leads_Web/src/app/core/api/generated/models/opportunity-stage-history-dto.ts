/* eslint-disable */

export interface OpportunityStageHistoryDto {
  changedAt?: string;
  changedByEmail?: string | null;
  changedByName?: string | null;
  changedByUserId?: string | null;
  fromStageId?: string | null;
  fromStageName?: string | null;
  id?: string;
  reason?: string | null;
  toStageId?: string;
  toStageName?: string;
}
