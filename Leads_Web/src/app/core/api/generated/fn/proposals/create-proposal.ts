/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalDetailsDto } from '../../models/proposal-details-dto';
import { ProposalUpsertRequest } from '../../models/proposal-upsert-request';

export interface CreateProposal$Params {
  opportunityId: string;
      body: ProposalUpsertRequest
}

export function createProposal(http: HttpClient, rootUrl: string, params: CreateProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
  const rb = new RequestBuilder(rootUrl, createProposal.PATH, 'post');
  if (params) {
    rb.path('opportunityId', params.opportunityId, {});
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

createProposal.PATH = '/api/v1/opportunities/{opportunityId}/proposals';
