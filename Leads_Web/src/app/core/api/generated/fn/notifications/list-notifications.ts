/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { NotificationCategory } from '../../models/notification-category';
import { NotificationSeverity } from '../../models/notification-severity';
import { PagedNotifications } from '../../models/paged-notifications';

export interface ListNotifications$Params {
  page?: number;
  pageSize?: number;
  isRead?: boolean;
  category?: NotificationCategory;
  minSeverity?: NotificationSeverity;

/**
 * Includes notifications whose cause already ended. Off by default — the bell is for what still applies.
 */
  includeResolved?: boolean;
}

export function listNotifications(http: HttpClient, rootUrl: string, params?: ListNotifications$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedNotifications>> {
  const rb = new RequestBuilder(rootUrl, listNotifications.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('isRead', params.isRead, {});
    rb.query('category', params.category, {});
    rb.query('minSeverity', params.minSeverity, {});
    rb.query('includeResolved', params.includeResolved, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PagedNotifications>;
    })
  );
}

listNotifications.PATH = '/api/v1/notifications';
