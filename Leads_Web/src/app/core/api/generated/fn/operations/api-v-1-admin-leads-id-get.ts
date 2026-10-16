/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadAdminDetails } from '../../models/lead-admin-details';

export interface ApiV1AdminLeadsIdGet$Params {
  id: string;

/**
 * Admin only; audits sensitive access
 */
  includeSensitive?: boolean;
}

export function apiV1AdminLeadsIdGet(http: HttpClient, rootUrl: string, params: ApiV1AdminLeadsIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
  const rb = new RequestBuilder(rootUrl, apiV1AdminLeadsIdGet.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
    rb.query('includeSensitive', params.includeSensitive, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadAdminDetails>;
    })
  );
}

apiV1AdminLeadsIdGet.PATH = '/api/v1/admin/leads/{id}';
