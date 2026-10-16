/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationTemplateDto } from '../../models/communication-template-dto';

export interface ListCommunicationTemplates$Params {
  onlyActive?: boolean;
}

export function listCommunicationTemplates(http: HttpClient, rootUrl: string, params?: ListCommunicationTemplates$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationTemplateDto>>> {
  const rb = new RequestBuilder(rootUrl, listCommunicationTemplates.PATH, 'get');
  if (params) {
    rb.query('onlyActive', params.onlyActive, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<CommunicationTemplateDto>>;
    })
  );
}

listCommunicationTemplates.PATH = '/api/v1/communication-templates';
