/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationChannel } from '../../models/communication-channel';
import { CommunicationDecisionDto } from '../../models/communication-decision-dto';
import { CommunicationPurpose } from '../../models/communication-purpose';

export interface CanSendCommunication$Params {
  contactId: string;
  channel: CommunicationChannel;
  purpose: CommunicationPurpose;
}

export function canSendCommunication(http: HttpClient, rootUrl: string, params: CanSendCommunication$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationDecisionDto>> {
  const rb = new RequestBuilder(rootUrl, canSendCommunication.PATH, 'get');
  if (params) {
    rb.path('contactId', params.contactId, {});
    rb.query('channel', params.channel, {});
    rb.query('purpose', params.purpose, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommunicationDecisionDto>;
    })
  );
}

canSendCommunication.PATH = '/api/v1/contacts/{contactId}/communication-preferences/can-send';
