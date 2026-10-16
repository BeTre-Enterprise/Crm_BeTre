/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadCreateRequest } from '../../models/lead-create-request';
import { LeadCreateResponse } from '../../models/lead-create-response';

export interface CreateLead$Params {
      body: LeadCreateRequest
}

export function createLead(http: HttpClient, rootUrl: string, params: CreateLead$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadCreateResponse>> {
  const rb = new RequestBuilder(rootUrl, createLead.PATH, 'post');
  if (params) {
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadCreateResponse>;
    })
  );
}

createLead.PATH = '/api/v1/leads';
