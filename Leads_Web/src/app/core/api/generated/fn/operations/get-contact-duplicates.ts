/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { DuplicateCandidatesResponse } from '../../models/duplicate-candidates-response';

export interface GetContactDuplicates$Params {
  contactId: string;
}

export function getContactDuplicates(http: HttpClient, rootUrl: string, params: GetContactDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
  const rb = new RequestBuilder(rootUrl, getContactDuplicates.PATH, 'get');
  if (params) {
    rb.query('contactId', params.contactId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<DuplicateCandidatesResponse>;
    })
  );
}

getContactDuplicates.PATH = '/api/v1/contacts/duplicates';
