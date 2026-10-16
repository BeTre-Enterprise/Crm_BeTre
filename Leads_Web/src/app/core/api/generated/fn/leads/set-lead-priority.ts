/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadAdminDetails } from '../../models/lead-admin-details';
import { LeadPriorityRequest } from '../../models/lead-priority-request';

export interface SetLeadPriority$Params {
  id: string;
      body: LeadPriorityRequest
}

export function setLeadPriority(http: HttpClient, rootUrl: string, params: SetLeadPriority$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
  const rb = new RequestBuilder(rootUrl, setLeadPriority.PATH, 'put');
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

setLeadPriority.PATH = '/api/v1/admin/leads/{id}/priority';
