/* eslint-disable */

import { LgpdAnonymizeScope } from '../models/lgpd-anonymize-scope';
export interface LgpdAnonymizeRequest {
  email: string;
  reason: string;
  scope?: LgpdAnonymizeScope;
}
