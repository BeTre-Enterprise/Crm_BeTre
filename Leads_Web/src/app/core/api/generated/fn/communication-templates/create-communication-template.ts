/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationTemplateCreateRequest } from '../../models/communication-template-create-request';
import { CommunicationTemplateDto } from '../../models/communication-template-dto';

export interface CreateCommunicationTemplate$Params {
      body: CommunicationTemplateCreateRequest
}

export function createCommunicationTemplate(http: HttpClient, rootUrl: string, params: CreateCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplateDto>> {
  const rb = new RequestBuilder(rootUrl, createCommunicationTemplate.PATH, 'post');
  if (params) {
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommunicationTemplateDto>;
    })
  );
}

createCommunicationTemplate.PATH = '/api/v1/communication-templates';
