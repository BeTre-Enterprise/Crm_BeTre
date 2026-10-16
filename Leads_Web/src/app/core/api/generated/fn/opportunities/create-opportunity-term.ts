/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityTerm } from '../../models/opportunity-term';
import { OpportunityTermUpsertRequest } from '../../models/opportunity-term-upsert-request';

export interface CreateOpportunityTerm$Params {
  id: string;
      body: OpportunityTermUpsertRequest
}

export function createOpportunityTerm(http: HttpClient, rootUrl: string, params: CreateOpportunityTerm$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityTerm>> {
  const rb = new RequestBuilder(rootUrl, createOpportunityTerm.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<OpportunityTerm>;
    })
  );
}

createOpportunityTerm.PATH = '/api/v1/opportunities/{id}/terms';
