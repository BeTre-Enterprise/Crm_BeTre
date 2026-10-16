/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PagedProposals } from '../../models/paged-proposals';
import { ProposalStatus } from '../../models/proposal-status';

export interface SearchProposals$Params {
  page?: number;
  pageSize?: number;
  opportunityId?: string;
  status?: ProposalStatus;
  sortBy?: string;
  sortDir?: 'asc' | 'desc';

/**
 * Also bring the proposals that left the lists. Requires `proposals.delete`; `403` otherwise. Explicit on purpose — the day-to-day list must not become the archive by accident.
 */
  includeRemoved?: boolean;
}

export function searchProposals(http: HttpClient, rootUrl: string, params?: SearchProposals$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedProposals>> {
  const rb = new RequestBuilder(rootUrl, searchProposals.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('opportunityId', params.opportunityId, {});
    rb.query('status', params.status, {});
    rb.query('sortBy', params.sortBy, {});
    rb.query('sortDir', params.sortDir, {});
    rb.query('includeRemoved', params.includeRemoved, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PagedProposals>;
    })
  );
}

searchProposals.PATH = '/api/v1/proposals';
