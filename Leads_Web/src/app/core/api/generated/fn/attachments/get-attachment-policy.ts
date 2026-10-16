/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { AttachmentPolicy } from '../../models/attachment-policy';

export interface GetAttachmentPolicy$Params {
}

export function getAttachmentPolicy(http: HttpClient, rootUrl: string, params?: GetAttachmentPolicy$Params, context?: HttpContext): Observable<StrictHttpResponse<AttachmentPolicy>> {
  const rb = new RequestBuilder(rootUrl, getAttachmentPolicy.PATH, 'get');
  if (params) {
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<AttachmentPolicy>;
    })
  );
}

getAttachmentPolicy.PATH = '/api/v1/attachments/policy';
