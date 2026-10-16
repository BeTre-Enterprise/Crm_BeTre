/* eslint-disable */

import { DuplicateCandidateDto } from '../models/duplicate-candidate-dto';
export interface LeadConversionSuggestions {
  companies: Array<DuplicateCandidateDto>;
  contacts: Array<DuplicateCandidateDto>;
  leadId: string;
}
