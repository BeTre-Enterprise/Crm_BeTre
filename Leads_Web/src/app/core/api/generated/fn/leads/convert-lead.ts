/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadConversionResult } from '../../models/lead-conversion-result';
import { LeadConvertRequest } from '../../models/lead-convert-request';

export interface ConvertLead$Params {
  id: string;
      body: LeadConvertRequest
}

export function convertLead(http: HttpClient, rootUrl: string, params: ConvertLead$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadConversionResult>> {
  const rb = new RequestBuilder(rootUrl, convertLead.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadConversionResult>;
    })
  );
}

convertLead.PATH = '/api/v1/admin/leads/{id}/convert';
