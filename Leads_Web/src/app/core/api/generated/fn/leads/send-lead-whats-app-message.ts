/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadWhatsAppMessage } from '../../models/lead-whats-app-message';
import { LeadWhatsAppSendRequest } from '../../models/lead-whats-app-send-request';

export interface SendLeadWhatsAppMessage$Params {
  id: string;
      body: LeadWhatsAppSendRequest
}

export function sendLeadWhatsAppMessage(http: HttpClient, rootUrl: string, params: SendLeadWhatsAppMessage$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadWhatsAppMessage>> {
  const rb = new RequestBuilder(rootUrl, sendLeadWhatsAppMessage.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadWhatsAppMessage>;
    })
  );
}

sendLeadWhatsAppMessage.PATH = '/api/v1/admin/leads/{id}/whatsapp/messages';
