/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialReasonDto } from '../../models/commercial-reason-dto';

export interface GetLeadDisqualificationReasonById$Params {
  id: string;
}

export function getLeadDisqualificationReasonById(http: HttpClient, rootUrl: string, params: GetLeadDisqualificationReasonById$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
  const rb = new RequestBuilder(rootUrl, getLeadDisqualificationReasonById.PATH, 'get');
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

getLeadDisqualificationReasonById.PATH = '/api/v1/lead-disqualification-reasons/{id}';
