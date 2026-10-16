/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationPreferenceDto } from '../../models/communication-preference-dto';
import { RecordPreferenceRequest } from '../../models/record-preference-request';

export interface RecordCommunicationPreference$Params {
  contactId: string;
      body: RecordPreferenceRequest
}

export function recordCommunicationPreference(http: HttpClient, rootUrl: string, params: RecordCommunicationPreference$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationPreferenceDto>> {
  const rb = new RequestBuilder(rootUrl, recordCommunicationPreference.PATH, 'put');
  if (params) {
    rb.path('contactId', params.contactId, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommunicationPreferenceDto>;
    })
  );
}

recordCommunicationPreference.PATH = '/api/v1/contacts/{contactId}/communication-preferences';
