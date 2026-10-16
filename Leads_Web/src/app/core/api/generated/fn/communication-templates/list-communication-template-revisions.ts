/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationTemplateRevisionDto } from '../../models/communication-template-revision-dto';

export interface ListCommunicationTemplateRevisions$Params {
  id: string;
}

export function listCommunicationTemplateRevisions(http: HttpClient, rootUrl: string, params: ListCommunicationTemplateRevisions$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationTemplateRevisionDto>>> {
  const rb = new RequestBuilder(rootUrl, listCommunicationTemplateRevisions.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<CommunicationTemplateRevisionDto>>;
    })
  );
}

listCommunicationTemplateRevisions.PATH = '/api/v1/communication-templates/{id}/revisions';
