/* eslint-disable */

export interface MergeResult {
  entityType: 'Lead' | 'Company' | 'Contact';
  loserId: string;
  mergedAt: string;

  /**
   * How many records of each kind changed owner, by kind. A single total would say "eighteen things moved" without saying whether they were notes or opportunities.
   */
  reassignedRelationships: {
[key: string]: number;
};

  /**
   * Fields whose value on the winner changed because of the merge.
   */
  updatedFields: Array<string>;
  winnerId: string;
}
