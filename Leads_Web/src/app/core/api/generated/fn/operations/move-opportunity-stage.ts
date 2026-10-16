/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { MoveOpportunityStageRequest } from '../../models/move-opportunity-stage-request';
import { OpportunityDto } from '../../models/opportunity-dto';

export interface MoveOpportunityStage$Params {
  id: string;
      body: MoveOpportunityStageRequest
}

export function moveOpportunityStage(http: HttpClient, rootUrl: string, params: MoveOpportunityStage$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
  const rb = new RequestBuilder(rootUrl, moveOpportunityStage.PATH, 'post');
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

moveOpportunityStage.PATH = '/api/v1/opportunities/{id}/move-stage';
