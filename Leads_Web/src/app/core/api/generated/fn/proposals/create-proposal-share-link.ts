/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalShareLinkCreatedDto } from '../../models/proposal-share-link-created-dto';
import { ProposalShareLinkCreateRequest } from '../../models/proposal-share-link-create-request';

export interface CreateProposalShareLink$Params {
  id: string;
      body?: ProposalShareLinkCreateRequest
}

export function createProposalShareLink(http: HttpClient, rootUrl: string, params: CreateProposalShareLink$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalShareLinkCreatedDto>> {
  const rb = new RequestBuilder(rootUrl, createProposalShareLink.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<ProposalShareLinkCreatedDto>;
    })
  );
}

createProposalShareLink.PATH = '/api/v1/proposals/{id}/share-link';
