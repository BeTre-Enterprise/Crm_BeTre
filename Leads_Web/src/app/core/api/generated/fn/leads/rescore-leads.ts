/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadRescoreResult } from '../../models/lead-rescore-result';

export interface RescoreLeads$Params {
  limit?: number;
}

export function rescoreLeads(http: HttpClient, rootUrl: string, params?: RescoreLeads$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadRescoreResult>> {
  const rb = new RequestBuilder(rootUrl, rescoreLeads.PATH, 'post');
  if (params) {
    rb.query('limit', params.limit, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadRescoreResult>;
    })
  );
}

rescoreLeads.PATH = '/api/v1/admin/leads/rescore';
