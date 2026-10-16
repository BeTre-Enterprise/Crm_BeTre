/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ActivityDto } from '../../models/activity-dto';

export interface ApiV1ActivitiesIdStartPost$Params {
  id: string;
}

export function apiV1ActivitiesIdStartPost(http: HttpClient, rootUrl: string, params: ApiV1ActivitiesIdStartPost$Params, context?: HttpContext): Observable<StrictHttpResponse<ActivityDto>> {
  const rb = new RequestBuilder(rootUrl, apiV1ActivitiesIdStartPost.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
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

apiV1ActivitiesIdStartPost.PATH = '/api/v1/activities/{id}/start';
