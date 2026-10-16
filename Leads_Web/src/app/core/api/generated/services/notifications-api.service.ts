/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { listNotificationPreferences } from '../fn/notifications/list-notification-preferences';
import { ListNotificationPreferences$Params } from '../fn/notifications/list-notification-preferences';
import { listNotifications } from '../fn/notifications/list-notifications';
import { ListNotifications$Params } from '../fn/notifications/list-notifications';
import { markAllNotificationsRead } from '../fn/notifications/mark-all-notifications-read';
import { MarkAllNotificationsRead$Params } from '../fn/notifications/mark-all-notifications-read';
import { MarkAllReadResponse } from '../models/mark-all-read-response';
import { markNotificationRead } from '../fn/notifications/mark-notification-read';
import { MarkNotificationRead$Params } from '../fn/notifications/mark-notification-read';
import { NotificationDto } from '../models/notification-dto';
import { NotificationPreferenceDto } from '../models/notification-preference-dto';
import { PagedNotifications } from '../models/paged-notifications';
import { setNotificationPreference } from '../fn/notifications/set-notification-preference';
import { SetNotificationPreference$Params } from '../fn/notifications/set-notification-preference';

@Injectable({ providedIn: 'root' })
export class NotificationsApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listNotifications()` */
  static readonly ListNotificationsPath = '/api/v1/notifications';

  /**
   * List authenticated user's notifications.
   *
   * Returns only internal notifications for the authenticated user.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listNotifications()` instead.
   *
   * This method doesn't expect any request body.
   */
  listNotifications$Response(params?: ListNotifications$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedNotifications>> {
    const obs = listNotifications(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List authenticated user's notifications.
   *
   * Returns only internal notifications for the authenticated user.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listNotifications$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listNotifications(params?: ListNotifications$Params, context?: HttpContext): Observable<PagedNotifications> {
    const resp = this.listNotifications$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedNotifications>): PagedNotifications => r.body)
    );
  }

  /** Path part for operation `markAllNotificationsRead()` */
  static readonly MarkAllNotificationsReadPath = '/api/v1/notifications/mark-all-read';

  /**
   * Mark every unread notification as read.
   *
   * Marks as read, not as resolved. "I saw it" is not "it no longer applies": the notification keeps standing while its cause exists.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `markAllNotificationsRead()` instead.
   *
   * This method doesn't expect any request body.
   */
  markAllNotificationsRead$Response(params?: MarkAllNotificationsRead$Params, context?: HttpContext): Observable<StrictHttpResponse<MarkAllReadResponse>> {
    const obs = markAllNotificationsRead(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Mark every unread notification as read.
   *
   * Marks as read, not as resolved. "I saw it" is not "it no longer applies": the notification keeps standing while its cause exists.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `markAllNotificationsRead$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  markAllNotificationsRead(params?: MarkAllNotificationsRead$Params, context?: HttpContext): Observable<MarkAllReadResponse> {
    const resp = this.markAllNotificationsRead$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<MarkAllReadResponse>): MarkAllReadResponse => r.body)
    );
  }

  /** Path part for operation `listNotificationPreferences()` */
  static readonly ListNotificationPreferencesPath = '/api/v1/notifications/preferences';

  /**
   * List the authenticated user's notification preferences.
   *
   * Returns every category, not only the ones the user has already touched — a screen that shows only what was configured hides exactly what can still be configured. A category with no stored row follows the catalog default; absence of a row means "use the default", never "off".
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listNotificationPreferences()` instead.
   *
   * This method doesn't expect any request body.
   */
  listNotificationPreferences$Response(params?: ListNotificationPreferences$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<NotificationPreferenceDto>>> {
    const obs = listNotificationPreferences(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List the authenticated user's notification preferences.
   *
   * Returns every category, not only the ones the user has already touched — a screen that shows only what was configured hides exactly what can still be configured. A category with no stored row follows the catalog default; absence of a row means "use the default", never "off".
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listNotificationPreferences$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listNotificationPreferences(params?: ListNotificationPreferences$Params, context?: HttpContext): Observable<Array<NotificationPreferenceDto>> {
    const resp = this.listNotificationPreferences$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<NotificationPreferenceDto>>): Array<NotificationPreferenceDto> => r.body)
    );
  }

  /** Path part for operation `setNotificationPreference()` */
  static readonly SetNotificationPreferencePath = '/api/v1/notifications/preferences/{category}';

  /**
   * Turn a notification category on or off.
   *
   * A mandatory category answers `400`. Preference does not reach the alert that exists to protect the account of whoever would receive it.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `setNotificationPreference()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  setNotificationPreference$Response(params: SetNotificationPreference$Params, context?: HttpContext): Observable<StrictHttpResponse<NotificationPreferenceDto>> {
    const obs = setNotificationPreference(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Turn a notification category on or off.
   *
   * A mandatory category answers `400`. Preference does not reach the alert that exists to protect the account of whoever would receive it.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `setNotificationPreference$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  setNotificationPreference(params: SetNotificationPreference$Params, context?: HttpContext): Observable<NotificationPreferenceDto> {
    const resp = this.setNotificationPreference$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<NotificationPreferenceDto>): NotificationPreferenceDto => r.body)
    );
  }

  /** Path part for operation `markNotificationRead()` */
  static readonly MarkNotificationReadPath = '/api/v1/notifications/{id}/mark-read';

  /**
   * Mark notification as read.
   *
   * Marks one notification owned by the authenticated user as read.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `markNotificationRead()` instead.
   *
   * This method doesn't expect any request body.
   */
  markNotificationRead$Response(params: MarkNotificationRead$Params, context?: HttpContext): Observable<StrictHttpResponse<NotificationDto>> {
    const obs = markNotificationRead(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Mark notification as read.
   *
   * Marks one notification owned by the authenticated user as read.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `markNotificationRead$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  markNotificationRead(params: MarkNotificationRead$Params, context?: HttpContext): Observable<NotificationDto> {
    const resp = this.markNotificationRead$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<NotificationDto>): NotificationDto => r.body)
    );
  }

}
