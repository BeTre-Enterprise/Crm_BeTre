/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadQualificationResponse } from '../../models/lead-qualification-response';
import { LeadQualifyRequest } from '../../models/lead-qualify-request';

export interface ApiV1AdminLeadsIdQualifyPost$Params {
  id: string;
      body: LeadQualifyRequest
}

export function apiV1AdminLeadsIdQualifyPost(http: HttpClient, rootUrl: string, params: ApiV1AdminLeadsIdQualifyPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadQualificationResponse>> {
  const rb = new RequestBuilder(rootUrl, apiV1AdminLeadsIdQualifyPost.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadQualificationResponse>;
    })
  );
}

apiV1AdminLeadsIdQualifyPost.PATH = '/api/v1/admin/leads/{id}/qualify';
