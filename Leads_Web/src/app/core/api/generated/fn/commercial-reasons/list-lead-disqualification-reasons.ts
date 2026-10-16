/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialReasonDto } from '../../models/commercial-reason-dto';

export interface ListLeadDisqualificationReasons$Params {
  activeOnly?: boolean;
}

export function listLeadDisqualificationReasons(http: HttpClient, rootUrl: string, params?: ListLeadDisqualificationReasons$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommercialReasonDto>>> {
  const rb = new RequestBuilder(rootUrl, listLeadDisqualificationReasons.PATH, 'get');
  if (params) {
    rb.query('activeOnly', params.activeOnly, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<CommercialReasonDto>>;
    })
  );
}

listLeadDisqualificationReasons.PATH = '/api/v1/lead-disqualification-reasons';
