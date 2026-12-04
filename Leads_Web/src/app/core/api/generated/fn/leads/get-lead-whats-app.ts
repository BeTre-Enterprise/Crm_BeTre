/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadWhatsAppStatus } from '../../models/lead-whats-app-status';

export interface GetLeadWhatsApp$Params {
  id: string;
}

export function getLeadWhatsApp(http: HttpClient, rootUrl: string, params: GetLeadWhatsApp$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadWhatsAppStatus>> {
  const rb = new RequestBuilder(rootUrl, getLeadWhatsApp.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadWhatsAppStatus>;
    })
  );
}

getLeadWhatsApp.PATH = '/api/v1/admin/leads/{id}/whatsapp';
