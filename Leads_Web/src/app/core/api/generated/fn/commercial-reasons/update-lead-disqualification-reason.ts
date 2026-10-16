/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialReasonDto } from '../../models/commercial-reason-dto';
import { CommercialReasonUpdateRequest } from '../../models/commercial-reason-update-request';

export interface UpdateLeadDisqualificationReason$Params {
  id: string;
      body: CommercialReasonUpdateRequest
}

export function updateLeadDisqualificationReason(http: HttpClient, rootUrl: string, params: UpdateLeadDisqualificationReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
  const rb = new RequestBuilder(rootUrl, updateLeadDisqualificationReason.PATH, 'put');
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

updateLeadDisqualificationReason.PATH = '/api/v1/lead-disqualification-reasons/{id}';
