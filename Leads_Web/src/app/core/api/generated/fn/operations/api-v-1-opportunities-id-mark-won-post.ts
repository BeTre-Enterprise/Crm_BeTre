/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { MarkOpportunityWonRequest } from '../../models/mark-opportunity-won-request';
import { OpportunityDto } from '../../models/opportunity-dto';

export interface ApiV1OpportunitiesIdMarkWonPost$Params {
  id: string;
      body: MarkOpportunityWonRequest
}

export function apiV1OpportunitiesIdMarkWonPost(http: HttpClient, rootUrl: string, params: ApiV1OpportunitiesIdMarkWonPost$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
  const rb = new RequestBuilder(rootUrl, apiV1OpportunitiesIdMarkWonPost.PATH, 'post');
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

apiV1OpportunitiesIdMarkWonPost.PATH = '/api/v1/opportunities/{id}/mark-won';
