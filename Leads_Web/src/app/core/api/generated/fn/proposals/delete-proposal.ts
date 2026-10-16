/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalDetailsDto } from '../../models/proposal-details-dto';

export interface DeleteProposal$Params {
  id: string;
  reason?: string;

/**
 * Attempt to remove the row from the table. Only an orphan draft qualifies.
 */
  permanent?: boolean;
}

export function deleteProposal(http: HttpClient, rootUrl: string, params: DeleteProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
  const rb = new RequestBuilder(rootUrl, deleteProposal.PATH, 'delete');
  if (params) {
    rb.path('id', params.id, {});
    rb.query('reason', params.reason, {});
    rb.query('permanent', params.permanent, {});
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

deleteProposal.PATH = '/api/v1/proposals/{id}';
