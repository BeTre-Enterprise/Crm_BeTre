/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityStageDto } from '../../models/opportunity-stage-dto';
import { OpportunityStageRequest } from '../../models/opportunity-stage-request';

export interface UpdateOpportunityStage$Params {
  id: string;
      body: OpportunityStageRequest
}

export function updateOpportunityStage(http: HttpClient, rootUrl: string, params: UpdateOpportunityStage$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStageDto>> {
  const rb = new RequestBuilder(rootUrl, updateOpportunityStage.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<OpportunityStageDto>;
    })
  );
}

updateOpportunityStage.PATH = '/api/v1/opportunity-stages/{id}';
