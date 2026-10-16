/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { MarkOpportunityLostRequest } from '../../models/mark-opportunity-lost-request';
import { OpportunityDto } from '../../models/opportunity-dto';

export interface ApiV1OpportunitiesIdMarkLostPost$Params {
  id: string;
      body: MarkOpportunityLostRequest
}

export function apiV1OpportunitiesIdMarkLostPost(http: HttpClient, rootUrl: string, params: ApiV1OpportunitiesIdMarkLostPost$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
  const rb = new RequestBuilder(rootUrl, apiV1OpportunitiesIdMarkLostPost.PATH, 'post');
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

apiV1OpportunitiesIdMarkLostPost.PATH = '/api/v1/opportunities/{id}/mark-lost';
