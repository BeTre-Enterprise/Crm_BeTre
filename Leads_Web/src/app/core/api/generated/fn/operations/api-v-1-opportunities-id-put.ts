/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityDto } from '../../models/opportunity-dto';
import { OpportunityUpsertRequest } from '../../models/opportunity-upsert-request';

export interface ApiV1OpportunitiesIdPut$Params {
  id: string;
      body: OpportunityUpsertRequest
}

export function apiV1OpportunitiesIdPut(http: HttpClient, rootUrl: string, params: ApiV1OpportunitiesIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
  const rb = new RequestBuilder(rootUrl, apiV1OpportunitiesIdPut.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<OpportunityDto>;
    })
  );
}

apiV1OpportunitiesIdPut.PATH = '/api/v1/opportunities/{id}';
