/* eslint-disable */

import { ActivityOutcome } from '../models/activity-outcome';
export interface ActivityCompleteRequest {
  outcome?: ActivityOutcome;
  outcomeNotes?: string | null;
}
