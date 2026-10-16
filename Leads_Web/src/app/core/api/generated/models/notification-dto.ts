/* eslint-disable */

import { NotificationCategory } from '../models/notification-category';
import { NotificationSeverity } from '../models/notification-severity';
export interface NotificationDto {

  /**
   * Front-end route that resolves the notification.
   */
  actionUrl?: string | null;
  category?: NotificationCategory;
  createdAt?: string;
  expiresAt?: string | null;
  id?: string;
  isRead?: boolean;
  isResolved?: boolean;
  message?: string;
  metadataJson?: string | null;
  readAt?: string | null;
  relatedEntityId?: string | null;
  relatedEntityType?: string | null;

  /**
   * When the cause stopped existing. Distinct from `readAt`: "I saw it" is not "it no longer applies". The record is never deleted — it only stops being listed.
   */
  resolvedAt?: string | null;
  severity?: NotificationSeverity;
  title?: string;

  /**
   * Declared in NotificationCatalog. A type outside the catalog is refused at dispatch.
   */
  type?: string;
  userId?: string;
}
