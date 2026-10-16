/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { MarkAllReadResponse } from '../../models/mark-all-read-response';

export interface MarkAllNotificationsRead$Params {
}

export function markAllNotificationsRead(http: HttpClient, rootUrl: string, params?: MarkAllNotificationsRead$Params, context?: HttpContext): Observable<StrictHttpResponse<MarkAllReadResponse>> {
  const rb = new RequestBuilder(rootUrl, markAllNotificationsRead.PATH, 'post');
  if (params) {
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<MarkAllReadResponse>;
    })
  );
}

markAllNotificationsRead.PATH = '/api/v1/notifications/mark-all-read';
