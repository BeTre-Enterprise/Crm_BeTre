/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadAdminDetails } from '../../models/lead-admin-details';
import { LeadAdminUpsertRequest } from '../../models/lead-admin-upsert-request';

export interface ApiV1AdminLeadsPost$Params {
      body: LeadAdminUpsertRequest
}

export function apiV1AdminLeadsPost(http: HttpClient, rootUrl: string, params: ApiV1AdminLeadsPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
  const rb = new RequestBuilder(rootUrl, apiV1AdminLeadsPost.PATH, 'post');
  if (params) {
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

apiV1AdminLeadsPost.PATH = '/api/v1/admin/leads';
