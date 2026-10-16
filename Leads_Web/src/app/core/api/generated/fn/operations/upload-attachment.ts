/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { AttachmentMetadataDto } from '../../models/attachment-metadata-dto';

export interface UploadAttachment$Params {
      body: {
'entityType': 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal';
'entityId': string;
'file': Blob;
'externalReference'?: string | null;
'notes'?: string | null;
}
}

export function uploadAttachment(http: HttpClient, rootUrl: string, params: UploadAttachment$Params, context?: HttpContext): Observable<StrictHttpResponse<AttachmentMetadataDto>> {
  const rb = new RequestBuilder(rootUrl, uploadAttachment.PATH, 'post');
  if (params) {
    rb.body(params.body, 'multipart/form-data');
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

uploadAttachment.PATH = '/api/v1/attachments/upload';
