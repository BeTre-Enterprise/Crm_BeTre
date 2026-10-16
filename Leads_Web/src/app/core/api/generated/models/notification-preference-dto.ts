/* eslint-disable */

import { NotificationCategory } from '../models/notification-category';
export interface NotificationPreferenceDto {
  category?: NotificationCategory;
  isEnabled?: boolean;

  /**
   * What "reset to default" would do.
   */
  isEnabledByDefault?: boolean;

  /**
   * When true
   */
  isMandatory?: boolean;
}
