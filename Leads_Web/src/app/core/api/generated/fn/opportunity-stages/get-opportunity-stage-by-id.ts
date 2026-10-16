/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityStageDto } from '../../models/opportunity-stage-dto';

export interface GetOpportunityStageById$Params {
  id: string;
}

export function getOpportunityStageById(http: HttpClient, rootUrl: string, params: GetOpportunityStageById$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStageDto>> {
  const rb = new RequestBuilder(rootUrl, getOpportunityStageById.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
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

getOpportunityStageById.PATH = '/api/v1/opportunity-stages/{id}';
