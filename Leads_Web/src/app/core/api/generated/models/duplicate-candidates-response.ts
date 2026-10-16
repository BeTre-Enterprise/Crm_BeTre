/* eslint-disable */

import { DuplicateAction } from '../models/duplicate-action';
import { DuplicateCandidateDto } from '../models/duplicate-candidate-dto';
export interface DuplicateCandidatesResponse {
  candidates: Array<DuplicateCandidateDto>;
  entityType: 'Lead' | 'Company' | 'Contact';

  /**
   * The most severe recommendation among the candidates.
   */
  recommendedAction: DuplicateAction;
  sourceId: string;
}
