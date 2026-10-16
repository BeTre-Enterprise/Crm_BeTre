/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityStageHistoryDto } from '../../models/opportunity-stage-history-dto';

export interface GetOpportunityStageHistory$Params {
  id: string;
}

export function getOpportunityStageHistory(http: HttpClient, rootUrl: string, params: GetOpportunityStageHistory$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityStageHistoryDto>>> {
  const rb = new RequestBuilder(rootUrl, getOpportunityStageHistory.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<OpportunityStageHistoryDto>>;
    })
  );
}

getOpportunityStageHistory.PATH = '/api/v1/opportunities/{id}/stage-history';
