/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityTerm } from '../../models/opportunity-term';

export interface ListOpportunityTerms$Params {
  id: string;
}

export function listOpportunityTerms(http: HttpClient, rootUrl: string, params: ListOpportunityTerms$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityTerm>>> {
  const rb = new RequestBuilder(rootUrl, listOpportunityTerms.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<OpportunityTerm>>;
    })
  );
}

listOpportunityTerms.PATH = '/api/v1/opportunities/{id}/terms';
