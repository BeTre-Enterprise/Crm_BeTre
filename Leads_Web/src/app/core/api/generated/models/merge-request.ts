/* eslint-disable */

export interface MergeRequest {
  fieldStrategy?: ({
[key: string]: 'winner' | 'loser' | 'preferNonEmpty';
}) | null;
  loserId: string;
  notes?: string | null;

  /**
   * The fingerprint returned by the preview. Optional — calling merge directly still works — but sending it back turns a confirmation over changed state into a conflict (merge_preview_stale) instead of executing on something else.
   */
  previewToken?: string | null;
}
