/* eslint-disable */

import { DuplicateAction } from '../models/duplicate-action';
import { DuplicateConfidence } from '../models/duplicate-confidence';
export interface DuplicateCandidateDto {
  confidence: DuplicateConfidence;
  createdAt: string;
  displayName: string;
  entityType: 'Lead' | 'Company' | 'Contact';
  id: string;

  /**
   * Which signals matched, so the candidate explains why it was suggested.
   */
  matchReasons: Array<string>;
  ownerUserId?: string | null;
  recommendedAction: DuplicateAction;
}
