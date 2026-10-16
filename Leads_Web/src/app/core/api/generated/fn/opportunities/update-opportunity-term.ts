/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityTerm } from '../../models/opportunity-term';
import { OpportunityTermUpsertRequest } from '../../models/opportunity-term-upsert-request';

export interface UpdateOpportunityTerm$Params {
  id: string;
  termId: string;
      body: OpportunityTermUpsertRequest
}

export function updateOpportunityTerm(http: HttpClient, rootUrl: string, params: UpdateOpportunityTerm$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityTerm>> {
  const rb = new RequestBuilder(rootUrl, updateOpportunityTerm.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.path('termId', params.termId, {});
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

updateOpportunityTerm.PATH = '/api/v1/opportunities/{id}/terms/{termId}';
