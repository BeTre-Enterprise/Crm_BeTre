/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { NotificationPreferenceDto } from '../../models/notification-preference-dto';

export interface ListNotificationPreferences$Params {
}

export function listNotificationPreferences(http: HttpClient, rootUrl: string, params?: ListNotificationPreferences$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<NotificationPreferenceDto>>> {
  const rb = new RequestBuilder(rootUrl, listNotificationPreferences.PATH, 'get');
  if (params) {
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<NotificationPreferenceDto>>;
    })
  );
}

listNotificationPreferences.PATH = '/api/v1/notifications/preferences';
