/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadAdminDetails } from '../../models/lead-admin-details';
import { LeadAssignOwnerRequest } from '../../models/lead-assign-owner-request';

export interface ApiV1AdminLeadsIdAssignOwnerPost$Params {
  id: string;
      body: LeadAssignOwnerRequest
}

export function apiV1AdminLeadsIdAssignOwnerPost(http: HttpClient, rootUrl: string, params: ApiV1AdminLeadsIdAssignOwnerPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
  const rb = new RequestBuilder(rootUrl, apiV1AdminLeadsIdAssignOwnerPost.PATH, 'post');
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

apiV1AdminLeadsIdAssignOwnerPost.PATH = '/api/v1/admin/leads/{id}/assign-owner';
