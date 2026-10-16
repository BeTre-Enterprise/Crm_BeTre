/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalCancelRequest } from '../../models/proposal-cancel-request';
import { ProposalDetailsDto } from '../../models/proposal-details-dto';

export interface CancelProposal$Params {
  id: string;
      body: ProposalCancelRequest
}

export function cancelProposal(http: HttpClient, rootUrl: string, params: CancelProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
  const rb = new RequestBuilder(rootUrl, cancelProposal.PATH, 'post');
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

cancelProposal.PATH = '/api/v1/proposals/{id}/cancel';
