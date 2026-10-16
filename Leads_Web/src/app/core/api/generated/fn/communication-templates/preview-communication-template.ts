/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationTemplatePreviewDto } from '../../models/communication-template-preview-dto';
import { CommunicationTemplatePreviewRequest } from '../../models/communication-template-preview-request';

export interface PreviewCommunicationTemplate$Params {
  id: string;
      body: CommunicationTemplatePreviewRequest
}

export function previewCommunicationTemplate(http: HttpClient, rootUrl: string, params: PreviewCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplatePreviewDto>> {
  const rb = new RequestBuilder(rootUrl, previewCommunicationTemplate.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommunicationTemplatePreviewDto>;
    })
  );
}

previewCommunicationTemplate.PATH = '/api/v1/communication-templates/{id}/preview';
