/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialReasonDto } from '../../models/commercial-reason-dto';
import { CommercialReasonUpdateRequest } from '../../models/commercial-reason-update-request';

export interface UpdateOpportunityLossReason$Params {
  id: string;
      body: CommercialReasonUpdateRequest
}

export function updateOpportunityLossReason(http: HttpClient, rootUrl: string, params: UpdateOpportunityLossReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
  const rb = new RequestBuilder(rootUrl, updateOpportunityLossReason.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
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

updateOpportunityLossReason.PATH = '/api/v1/opportunity-loss-reasons/{id}';
