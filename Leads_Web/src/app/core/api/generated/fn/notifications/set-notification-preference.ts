/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { NotificationCategory } from '../../models/notification-category';
import { NotificationPreferenceDto } from '../../models/notification-preference-dto';
import { NotificationPreferenceUpdateRequest } from '../../models/notification-preference-update-request';

export interface SetNotificationPreference$Params {
  category: NotificationCategory;
      body: NotificationPreferenceUpdateRequest
}

export function setNotificationPreference(http: HttpClient, rootUrl: string, params: SetNotificationPreference$Params, context?: HttpContext): Observable<StrictHttpResponse<NotificationPreferenceDto>> {
  const rb = new RequestBuilder(rootUrl, setNotificationPreference.PATH, 'put');
  if (params) {
    rb.path('category', params.category, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<NotificationPreferenceDto>;
    })
  );
}

setNotificationPreference.PATH = '/api/v1/notifications/preferences/{category}';
