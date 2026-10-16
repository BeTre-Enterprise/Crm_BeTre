/* eslint-disable */

import { MergeFieldPreview } from '../models/merge-field-preview';
export interface MergePreviewResult {

  /**
   * What prevents the merge; empty means it goes through. Detecting it here avoids the sequence where someone reviews everything, confirms, and only then finds out the operation was never possible.
   */
  blockers: Array<string>;
  canMerge: boolean;
  entityType: 'Lead' | 'Company' | 'Contact';
  fields: Array<MergeFieldPreview>;
  loserId: string;
  loserLabel: string;
  previewToken: string;

  /**
   * How many records of each kind change owner.
   */
  relationships: {
[key: string]: number;
};
  winnerId: string;
  winnerLabel: string;
}
