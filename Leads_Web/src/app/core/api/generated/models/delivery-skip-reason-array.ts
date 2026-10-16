/* eslint-disable */

import { DeliverySkipReason } from './delivery-skip-reason';

/**
 * Each possible value of `DeliverySkipReason`
 */
export const DELIVERY_SKIP_REASON: DeliverySkipReason[] = [
  'None',
  'NotAllowed',
  'NoAddress',
  'TemplateInactive',
  'RenderFailed',
  'RuleInactive'
];