/* eslint-disable */

export interface MergeFieldPreview {
  field: string;
  loserValue?: string | null;
  resultingValue?: string | null;
  strategy: 'winner' | 'loser' | 'preferNonEmpty';
  winnerValue?: string | null;

  /**
   * Whether the winner's value changes. That is what separates "the two differ" from "the winner's value is about to be replaced" — the information that makes someone stop and look.
   */
  wouldChangeWinner: boolean;
}
