/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PublicProposalDto } from '../../models/public-proposal-dto';

export interface ViewPublicProposal$Params {
  token: string;
}

export function viewPublicProposal(http: HttpClient, rootUrl: string, params: ViewPublicProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<PublicProposalDto>> {
  const rb = new RequestBuilder(rootUrl, viewPublicProposal.PATH, 'get');
  if (params) {
    rb.path('token', params.token, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PublicProposalDto>;
    })
  );
}

viewPublicProposal.PATH = '/api/v1/public/proposals/{token}';
