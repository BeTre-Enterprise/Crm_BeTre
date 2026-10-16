/* eslint-disable */

import { WorkQueueItemDto } from '../models/work-queue-item-dto';
import { WorkQueueTypeCountDto } from '../models/work-queue-type-count-dto';
export interface WorkQueueResponse {

  /**
   * Counts per type, unaffected by the type and severity filters. Someone looking only at overdue activities still sees that four proposals are expiring next to them.
   */
  countsByType?: Array<WorkQueueTypeCountDto>;
  generatedAtUtc?: string;

  /**
   * A source hit its per-source cap and not everything was ranked. Saying so is what stops "20 of 200" from reading as the real size of the problem.
   */
  isTruncated?: boolean;
  items?: Array<WorkQueueItemDto>;
  ownerId?: string;
  page?: number;
  pageSize?: number;

  /**
   * Ranked items matching the filters — the pageable total.
   */
  total?: number;
}
