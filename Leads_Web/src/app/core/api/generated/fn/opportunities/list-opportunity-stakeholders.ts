/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityStakeholder } from '../../models/opportunity-stakeholder';

export interface ListOpportunityStakeholders$Params {
  id: string;
}

export function listOpportunityStakeholders(http: HttpClient, rootUrl: string, params: ListOpportunityStakeholders$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityStakeholder>>> {
  const rb = new RequestBuilder(rootUrl, listOpportunityStakeholders.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<OpportunityStakeholder>>;
    })
  );
}

listOpportunityStakeholders.PATH = '/api/v1/opportunities/{id}/stakeholders';
