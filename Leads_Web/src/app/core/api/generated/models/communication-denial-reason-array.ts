/* eslint-disable */

import { CommunicationDenialReason } from './communication-denial-reason';

/**
 * Each possible value of `CommunicationDenialReason`
 */
export const COMMUNICATION_DENIAL_REASON: CommunicationDenialReason[] = [
  'None',
  'OptedOut',
  'Blocked',
  'NoConsent',
  'ChannelBlocked'
];