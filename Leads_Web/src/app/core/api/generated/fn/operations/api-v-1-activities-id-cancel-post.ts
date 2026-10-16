/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ActivityCancelRequest } from '../../models/activity-cancel-request';
import { ActivityDto } from '../../models/activity-dto';

export interface ApiV1ActivitiesIdCancelPost$Params {
  id: string;
      body?: ActivityCancelRequest
}

export function apiV1ActivitiesIdCancelPost(http: HttpClient, rootUrl: string, params: ApiV1ActivitiesIdCancelPost$Params, context?: HttpContext): Observable<StrictHttpResponse<ActivityDto>> {
  const rb = new RequestBuilder(rootUrl, apiV1ActivitiesIdCancelPost.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<ActivityDto>;
    })
  );
}

apiV1ActivitiesIdCancelPost.PATH = '/api/v1/activities/{id}/cancel';
