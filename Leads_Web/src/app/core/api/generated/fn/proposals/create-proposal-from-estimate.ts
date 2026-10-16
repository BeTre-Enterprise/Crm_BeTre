/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalDetailsDto } from '../../models/proposal-details-dto';
import { ProposalFromEstimateRequest } from '../../models/proposal-from-estimate-request';

export interface CreateProposalFromEstimate$Params {
      body: ProposalFromEstimateRequest
}

export function createProposalFromEstimate(http: HttpClient, rootUrl: string, params: CreateProposalFromEstimate$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
  const rb = new RequestBuilder(rootUrl, createProposalFromEstimate.PATH, 'post');
  if (params) {
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<ProposalDetailsDto>;
    })
  );
}

createProposalFromEstimate.PATH = '/api/v1/proposals/from-estimate';
