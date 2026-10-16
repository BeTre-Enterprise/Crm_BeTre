/* eslint-disable */

export interface OpportunityStageDto {

  /**
   * The stage's attention window, in days. Null when the stage sets none.
   */
  attentionDays?: number | null;
  createdAt: string;
  description?: string | null;
  id: string;
  isActive: boolean;
  name: string;
  sortOrder: number;
  updatedAt?: string | null;
}
