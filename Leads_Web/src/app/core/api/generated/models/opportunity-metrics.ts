/* eslint-disable */

export interface OpportunityMetrics {
  ageInDays: number;
  attachmentCount: number;
  daysInCurrentStage: number;

  /**
   * Days since anything commercial was recorded. Null when there never was any — which is different from "a long time ago" and must stay different.
   */
  daysSinceLastActivity?: number | null;
  estimateCount: number;

  /**
   * Open deal with no next conversation scheduled — the simplest and most useful signal.
   */
  hasNoNextStep: boolean;

  /**
   * The expected close date has passed and the deal is still open.
   */
  isCloseDateOverdue: boolean;

  /**
   * The deal passed its stage's attention window. Nothing closes, moves or reprioritises a deal because of it.
   */
  isStalled: boolean;
  lastInteractionAt?: string | null;
  nextActivityAt?: string | null;
  noteCount: number;
  openActivityCount: number;
  overdueActivityCount: number;
  proposalCount: number;

  /**
   * The current stage's attention window, in days. Null when the stage sets none — and none means no deadline, not a zero one.
   */
  stageAttentionDays?: number | null;

  /**
   * How many people take part in the deal. The screen lists the first few; the count says how many exist — a deal with eight people involved is not negotiated like a deal with one.
   */
  stakeholderCount: number;
}
