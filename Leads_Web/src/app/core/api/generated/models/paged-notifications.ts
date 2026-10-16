/* eslint-disable */

import { NotificationDto } from '../models/notification-dto';
export interface PagedNotifications {
  items?: Array<NotificationDto>;
  page?: number;
  pageSize?: number;
  total?: number;
}
