/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalDetailsDto } from '../../models/proposal-details-dto';
import { ProposalRejectRequest } from '../../models/proposal-reject-request';

export interface RejectProposal$Params {
  id: string;
      body: ProposalRejectRequest
}

export function rejectProposal(http: HttpClient, rootUrl: string, params: RejectProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
  const rb = new RequestBuilder(rootUrl, rejectProposal.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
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

rejectProposal.PATH = '/api/v1/proposals/{id}/reject';
