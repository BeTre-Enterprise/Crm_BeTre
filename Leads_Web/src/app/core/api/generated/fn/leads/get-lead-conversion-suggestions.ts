/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadConversionSuggestions } from '../../models/lead-conversion-suggestions';

export interface GetLeadConversionSuggestions$Params {
  id: string;
}

export function getLeadConversionSuggestions(http: HttpClient, rootUrl: string, params: GetLeadConversionSuggestions$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadConversionSuggestions>> {
  const rb = new RequestBuilder(rootUrl, getLeadConversionSuggestions.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadConversionSuggestions>;
    })
  );
}

getLeadConversionSuggestions.PATH = '/api/v1/admin/leads/{id}/conversion-suggestions';
