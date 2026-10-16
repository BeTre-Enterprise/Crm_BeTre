/* eslint-disable */

/**
 * Why an item is in the queue. Closed and short on purpose — a queue that shows everything prioritizes nothing.
 */
export type WorkQueueItemType = 'OverdueActivity' | 'ActivityDueToday' | 'UntriagedLead' | 'StalledOpportunity' | 'OpportunityWithoutNextStep' | 'OpportunityCloseDateOverdue' | 'ExpiredProposal' | 'ExpiringProposal';

