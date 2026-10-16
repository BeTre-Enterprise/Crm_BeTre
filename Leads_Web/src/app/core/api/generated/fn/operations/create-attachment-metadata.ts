/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { AttachmentMetadataCreateRequest } from '../../models/attachment-metadata-create-request';
import { AttachmentMetadataDto } from '../../models/attachment-metadata-dto';

export interface CreateAttachmentMetadata$Params {
      body: AttachmentMetadataCreateRequest
}

export function createAttachmentMetadata(http: HttpClient, rootUrl: string, params: CreateAttachmentMetadata$Params, context?: HttpContext): Observable<StrictHttpResponse<AttachmentMetadataDto>> {
  const rb = new RequestBuilder(rootUrl, createAttachmentMetadata.PATH, 'post');
  if (params) {
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<AttachmentMetadataDto>;
    })
  );
}

createAttachmentMetadata.PATH = '/api/v1/attachments/metadata';
