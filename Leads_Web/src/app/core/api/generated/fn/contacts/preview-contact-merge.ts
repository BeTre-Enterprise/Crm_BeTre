/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { MergePreviewResult } from '../../models/merge-preview-result';
import { MergeRequest } from '../../models/merge-request';

export interface PreviewContactMerge$Params {
  winnerId: string;
      body: MergeRequest
}

export function previewContactMerge(http: HttpClient, rootUrl: string, params: PreviewContactMerge$Params, context?: HttpContext): Observable<StrictHttpResponse<MergePreviewResult>> {
  const rb = new RequestBuilder(rootUrl, previewContactMerge.PATH, 'post');
  if (params) {
    rb.path('winnerId', params.winnerId, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<MergePreviewResult>;
    })
  );
}

previewContactMerge.PATH = '/api/v1/contacts/{winnerId}/merge/preview';
