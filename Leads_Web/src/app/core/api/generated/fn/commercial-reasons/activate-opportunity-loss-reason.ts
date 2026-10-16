/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialReasonDto } from '../../models/commercial-reason-dto';

export interface ActivateOpportunityLossReason$Params {
  id: string;
}

export function activateOpportunityLossReason(http: HttpClient, rootUrl: string, params: ActivateOpportunityLossReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
  const rb = new RequestBuilder(rootUrl, activateOpportunityLossReason.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommercialReasonDto>;
    })
  );
}

activateOpportunityLossReason.PATH = '/api/v1/opportunity-loss-reasons/{id}/activate';
