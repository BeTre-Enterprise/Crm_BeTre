/* eslint-disable */

export interface OpportunityStageStep {
  changedAt: string;
  changedByUserId?: string | null;

  /**
   * Days between this step and the next one; the most recent counts up to now.
   */
  daysInStage: number;
  fromStageId?: string | null;
  fromStageName?: string | null;
  id: string;
  reason?: string | null;
  toStageId: string;
  toStageName?: string | null;
}
