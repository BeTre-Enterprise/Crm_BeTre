/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialReasonCreateRequest } from '../../models/commercial-reason-create-request';
import { CommercialReasonDto } from '../../models/commercial-reason-dto';

export interface CreateLeadDisqualificationReason$Params {
      body: CommercialReasonCreateRequest
}

export function createLeadDisqualificationReason(http: HttpClient, rootUrl: string, params: CreateLeadDisqualificationReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
  const rb = new RequestBuilder(rootUrl, createLeadDisqualificationReason.PATH, 'post');
  if (params) {
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommercialReasonDto>;
    })
  );
}

createLeadDisqualificationReason.PATH = '/api/v1/lead-disqualification-reasons';
