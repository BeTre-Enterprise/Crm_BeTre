/* eslint-disable */

export interface OpportunityStageRequest {

  /**
   * After how many days in this stage a deal deserves attention. Null means no deadline, not a zero one. This is **not automation**: nothing closes, moves or reprioritises a deal because of this number — it only decides when the CRM says "this one stopped", which is the difference between reminding the team and deciding for them.
   */
  attentionDays?: number | null;
  description?: string | null;
  isActive?: boolean;
  name: string;
  sortOrder: number;
}
