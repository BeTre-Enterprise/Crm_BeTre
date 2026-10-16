/* eslint-disable */

import { DeliveryFailureKind } from './delivery-failure-kind';

/**
 * Each possible value of `DeliveryFailureKind`
 */
export const DELIVERY_FAILURE_KIND: DeliveryFailureKind[] = [
  'None',
  'Transient',
  'Permanent',
  'Configuration'
];