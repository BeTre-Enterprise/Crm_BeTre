/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalDetailsDto } from '../../models/proposal-details-dto';

export interface AcceptProposal$Params {
  id: string;
}

export function acceptProposal(http: HttpClient, rootUrl: string, params: AcceptProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
  const rb = new RequestBuilder(rootUrl, acceptProposal.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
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

acceptProposal.PATH = '/api/v1/proposals/{id}/accept';
