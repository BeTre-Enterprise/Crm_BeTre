/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationPreferenceChangeDto } from '../../models/communication-preference-change-dto';

export interface CommunicationPreferenceHistory$Params {
  contactId: string;
}

export function communicationPreferenceHistory(http: HttpClient, rootUrl: string, params: CommunicationPreferenceHistory$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationPreferenceChangeDto>>> {
  const rb = new RequestBuilder(rootUrl, communicationPreferenceHistory.PATH, 'get');
  if (params) {
    rb.path('contactId', params.contactId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<CommunicationPreferenceChangeDto>>;
    })
  );
}

communicationPreferenceHistory.PATH = '/api/v1/contacts/{contactId}/communication-preferences/history';
