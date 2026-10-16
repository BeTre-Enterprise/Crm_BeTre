/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityDto } from '../../models/opportunity-dto';

export interface ApiV1OpportunitiesIdGet$Params {
  id: string;
}

export function apiV1OpportunitiesIdGet(http: HttpClient, rootUrl: string, params: ApiV1OpportunitiesIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
  const rb = new RequestBuilder(rootUrl, apiV1OpportunitiesIdGet.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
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

apiV1OpportunitiesIdGet.PATH = '/api/v1/opportunities/{id}';
