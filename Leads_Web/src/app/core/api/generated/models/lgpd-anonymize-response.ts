/* eslint-disable */

import { LgpdAnonymizeCounts } from '../models/lgpd-anonymize-counts';
export interface LgpdAnonymizeResponse {
  anonymized?: boolean;
  counts?: LgpdAnonymizeCounts;
  emailHash?: string;
  reason?: string;
}
