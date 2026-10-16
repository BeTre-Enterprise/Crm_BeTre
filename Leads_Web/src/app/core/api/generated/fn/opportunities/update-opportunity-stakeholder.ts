/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityStakeholder } from '../../models/opportunity-stakeholder';
import { OpportunityStakeholderUpsertRequest } from '../../models/opportunity-stakeholder-upsert-request';

export interface UpdateOpportunityStakeholder$Params {
  id: string;
  stakeholderId: string;
      body: OpportunityStakeholderUpsertRequest
}

export function updateOpportunityStakeholder(http: HttpClient, rootUrl: string, params: UpdateOpportunityStakeholder$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStakeholder>> {
  const rb = new RequestBuilder(rootUrl, updateOpportunityStakeholder.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.path('stakeholderId', params.stakeholderId, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<OpportunityStakeholder>;
    })
  );
}

updateOpportunityStakeholder.PATH = '/api/v1/opportunities/{id}/stakeholders/{stakeholderId}';
