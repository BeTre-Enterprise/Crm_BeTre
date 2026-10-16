/* eslint-disable */

import { WorkQueueItemType } from './work-queue-item-type';

/**
 * Each possible value of `WorkQueueItemType`
 */
export const WORK_QUEUE_ITEM_TYPE: WorkQueueItemType[] = [
  'OverdueActivity',
  'ActivityDueToday',
  'UntriagedLead',
  'StalledOpportunity',
  'OpportunityWithoutNextStep',
  'OpportunityCloseDateOverdue',
  'ExpiredProposal',
  'ExpiringProposal'
];