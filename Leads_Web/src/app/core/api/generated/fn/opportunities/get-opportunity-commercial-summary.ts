/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityCommercialSummary } from '../../models/opportunity-commercial-summary';

export interface GetOpportunityCommercialSummary$Params {
  id: string;
}

export function getOpportunityCommercialSummary(http: HttpClient, rootUrl: string, params: GetOpportunityCommercialSummary$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCommercialSummary>> {
  const rb = new RequestBuilder(rootUrl, getOpportunityCommercialSummary.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<OpportunityCommercialSummary>;
    })
  );
}

getOpportunityCommercialSummary.PATH = '/api/v1/opportunities/{id}/commercial-summary';
