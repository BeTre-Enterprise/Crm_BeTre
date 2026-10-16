/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalDetailsDto } from '../../models/proposal-details-dto';

export interface GetProposalById$Params {
  id: string;

/**
 * Also resolve a proposal that left the lists. Requires `proposals.delete`.
 */
  includeRemoved?: boolean;
}

export function getProposalById(http: HttpClient, rootUrl: string, params: GetProposalById$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
  const rb = new RequestBuilder(rootUrl, getProposalById.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
    rb.query('includeRemoved', params.includeRemoved, {});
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

getProposalById.PATH = '/api/v1/proposals/{id}';
