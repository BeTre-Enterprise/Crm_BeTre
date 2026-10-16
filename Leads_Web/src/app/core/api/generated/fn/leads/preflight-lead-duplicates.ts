/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { DuplicateCandidatesResponse } from '../../models/duplicate-candidates-response';
import { LeadPreflightRequest } from '../../models/lead-preflight-request';

export interface PreflightLeadDuplicates$Params {
      body: LeadPreflightRequest
}

export function preflightLeadDuplicates(http: HttpClient, rootUrl: string, params: PreflightLeadDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
  const rb = new RequestBuilder(rootUrl, preflightLeadDuplicates.PATH, 'post');
  if (params) {
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<DuplicateCandidatesResponse>;
    })
  );
}

preflightLeadDuplicates.PATH = '/api/v1/admin/leads/duplicates/preflight';
