/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialReasonCreateRequest } from '../../models/commercial-reason-create-request';
import { CommercialReasonDto } from '../../models/commercial-reason-dto';

export interface CreateOpportunityLossReason$Params {
      body: CommercialReasonCreateRequest
}

export function createOpportunityLossReason(http: HttpClient, rootUrl: string, params: CreateOpportunityLossReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
  const rb = new RequestBuilder(rootUrl, createOpportunityLossReason.PATH, 'post');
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

createOpportunityLossReason.PATH = '/api/v1/opportunity-loss-reasons';
