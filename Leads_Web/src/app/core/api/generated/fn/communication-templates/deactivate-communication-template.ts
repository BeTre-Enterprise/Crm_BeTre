/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationTemplateDto } from '../../models/communication-template-dto';

export interface DeactivateCommunicationTemplate$Params {
  id: string;
}

export function deactivateCommunicationTemplate(http: HttpClient, rootUrl: string, params: DeactivateCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplateDto>> {
  const rb = new RequestBuilder(rootUrl, deactivateCommunicationTemplate.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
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

deactivateCommunicationTemplate.PATH = '/api/v1/communication-templates/{id}/deactivate';
