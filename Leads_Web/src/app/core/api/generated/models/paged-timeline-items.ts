/* eslint-disable */

import { TimelineItem } from '../models/timeline-item';
export interface PagedTimelineItems {
  items?: Array<TimelineItem>;
  page?: number;
  pageSize?: number;
  total?: number;
}
