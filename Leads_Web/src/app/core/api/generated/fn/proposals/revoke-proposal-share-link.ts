/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalShareLinkStatusDto } from '../../models/proposal-share-link-status-dto';

export interface RevokeProposalShareLink$Params {
  id: string;
  reason?: string;
}

export function revokeProposalShareLink(http: HttpClient, rootUrl: string, params: RevokeProposalShareLink$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalShareLinkStatusDto>> {
  const rb = new RequestBuilder(rootUrl, revokeProposalShareLink.PATH, 'delete');
  if (params) {
    rb.path('id', params.id, {});
    rb.query('reason', params.reason, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<ProposalShareLinkStatusDto>;
    })
  );
}

revokeProposalShareLink.PATH = '/api/v1/proposals/{id}/share-link';
