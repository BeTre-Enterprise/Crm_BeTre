/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialAgreementDto } from '../../models/commercial-agreement-dto';

export interface GetCommercialAgreementByOpportunity$Params {
  opportunityId: string;
}

export function getCommercialAgreementByOpportunity(http: HttpClient, rootUrl: string, params: GetCommercialAgreementByOpportunity$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialAgreementDto>> {
  const rb = new RequestBuilder(rootUrl, getCommercialAgreementByOpportunity.PATH, 'get');
  if (params) {
    rb.path('opportunityId', params.opportunityId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommercialAgreementDto>;
    })
  );
}

getCommercialAgreementByOpportunity.PATH = '/api/v1/opportunities/{opportunityId}/commercial-agreement';
