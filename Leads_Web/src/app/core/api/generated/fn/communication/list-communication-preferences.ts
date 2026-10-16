/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationPreferenceDto } from '../../models/communication-preference-dto';

export interface ListCommunicationPreferences$Params {
  contactId: string;
}

export function listCommunicationPreferences(http: HttpClient, rootUrl: string, params: ListCommunicationPreferences$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationPreferenceDto>>> {
  const rb = new RequestBuilder(rootUrl, listCommunicationPreferences.PATH, 'get');
  if (params) {
    rb.path('contactId', params.contactId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<CommunicationPreferenceDto>>;
    })
  );
}

listCommunicationPreferences.PATH = '/api/v1/contacts/{contactId}/communication-preferences';
