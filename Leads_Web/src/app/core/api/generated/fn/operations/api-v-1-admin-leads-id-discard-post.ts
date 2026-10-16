/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadAdminDetails } from '../../models/lead-admin-details';
import { LeadDiscardRequest } from '../../models/lead-discard-request';

export interface ApiV1AdminLeadsIdDiscardPost$Params {
  id: string;
      body: LeadDiscardRequest
}

export function apiV1AdminLeadsIdDiscardPost(http: HttpClient, rootUrl: string, params: ApiV1AdminLeadsIdDiscardPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
  const rb = new RequestBuilder(rootUrl, apiV1AdminLeadsIdDiscardPost.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadAdminDetails>;
    })
  );
}

apiV1AdminLeadsIdDiscardPost.PATH = '/api/v1/admin/leads/{id}/discard';
