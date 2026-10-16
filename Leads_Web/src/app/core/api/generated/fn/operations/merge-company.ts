/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { MergeRequest } from '../../models/merge-request';
import { MergeResult } from '../../models/merge-result';

export interface MergeCompany$Params {
  winnerId: string;
      body: MergeRequest
}

export function mergeCompany(http: HttpClient, rootUrl: string, params: MergeCompany$Params, context?: HttpContext): Observable<StrictHttpResponse<MergeResult>> {
  const rb = new RequestBuilder(rootUrl, mergeCompany.PATH, 'post');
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

mergeCompany.PATH = '/api/v1/companies/{winnerId}/merge';
