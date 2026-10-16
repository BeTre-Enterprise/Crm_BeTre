/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PublicProposalDecisionRequest } from '../../models/public-proposal-decision-request';
import { PublicProposalDecisionResultDto } from '../../models/public-proposal-decision-result-dto';

export interface RejectPublicProposal$Params {
  token: string;
      body: PublicProposalDecisionRequest
}

export function rejectPublicProposal(http: HttpClient, rootUrl: string, params: RejectPublicProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<PublicProposalDecisionResultDto>> {
  const rb = new RequestBuilder(rootUrl, rejectPublicProposal.PATH, 'post');
  if (params) {
    rb.path('token', params.token, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PublicProposalDecisionResultDto>;
    })
  );
}

rejectPublicProposal.PATH = '/api/v1/public/proposals/{token}/reject';
