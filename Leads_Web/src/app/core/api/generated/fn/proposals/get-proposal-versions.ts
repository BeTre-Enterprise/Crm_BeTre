/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ProposalVersionSummaryDto } from '../../models/proposal-version-summary-dto';

export interface GetProposalVersions$Params {
  opportunityId: string;
}

export function getProposalVersions(http: HttpClient, rootUrl: string, params: GetProposalVersions$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<ProposalVersionSummaryDto>>> {
  const rb = new RequestBuilder(rootUrl, getProposalVersions.PATH, 'get');
  if (params) {
    rb.path('opportunityId', params.opportunityId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<ProposalVersionSummaryDto>>;
    })
  );
}

getProposalVersions.PATH = '/api/v1/opportunities/{opportunityId}/proposals/versions';
