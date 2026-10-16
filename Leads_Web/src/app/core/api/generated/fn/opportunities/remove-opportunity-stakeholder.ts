/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

export interface RemoveOpportunityStakeholder$Params {
  id: string;
  stakeholderId: string;
}

export function removeOpportunityStakeholder(http: HttpClient, rootUrl: string, params: RemoveOpportunityStakeholder$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, removeOpportunityStakeholder.PATH, 'delete');
  if (params) {
    rb.path('id', params.id, {});
    rb.path('stakeholderId', params.stakeholderId, {});
  }

  return http.request(
    rb.build({ responseType: 'text', accept: '*/*', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return (r as HttpResponse<any>).clone({ body: undefined }) as StrictHttpResponse<void>;
    })
  );
}

removeOpportunityStakeholder.PATH = '/api/v1/opportunities/{id}/stakeholders/{stakeholderId}';
