/* eslint-disable */

export interface EstimateReorderLinesRequest {

  /**
   * Complete sequence of the estimate's line ids, in the desired order.
   */
  lineIds: Array<string>;
  rowVersion: string;
}
