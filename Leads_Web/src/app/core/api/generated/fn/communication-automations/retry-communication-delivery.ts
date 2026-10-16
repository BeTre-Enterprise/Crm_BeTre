/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationDeliveryDto } from '../../models/communication-delivery-dto';

export interface RetryCommunicationDelivery$Params {
  id: string;
}

export function retryCommunicationDelivery(http: HttpClient, rootUrl: string, params: RetryCommunicationDelivery$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationDeliveryDto>> {
  const rb = new RequestBuilder(rootUrl, retryCommunicationDelivery.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommunicationDeliveryDto>;
    })
  );
}

retryCommunicationDelivery.PATH = '/api/v1/communication-deliveries/{id}/retry';
