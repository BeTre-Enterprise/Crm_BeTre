/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { MergeRequest } from '../../models/merge-request';
import { MergeResult } from '../../models/merge-result';

export interface MergeContact$Params {
  winnerId: string;
      body: MergeRequest
}

export function mergeContact(http: HttpClient, rootUrl: string, params: MergeContact$Params, context?: HttpContext): Observable<StrictHttpResponse<MergeResult>> {
  const rb = new RequestBuilder(rootUrl, mergeContact.PATH, 'post');
  if (params) {
    rb.path('winnerId', params.winnerId, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<MergeResult>;
    })
  );
}

mergeContact.PATH = '/api/v1/contacts/{winnerId}/merge';
