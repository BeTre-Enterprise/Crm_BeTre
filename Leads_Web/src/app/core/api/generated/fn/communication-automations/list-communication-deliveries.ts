/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommunicationDeliveryDto } from '../../models/communication-delivery-dto';
import { DeliveryStatus } from '../../models/delivery-status';

export interface ListCommunicationDeliveries$Params {
  ruleId?: string;
  status?: DeliveryStatus;
  take?: number;
}

export function listCommunicationDeliveries(http: HttpClient, rootUrl: string, params?: ListCommunicationDeliveries$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationDeliveryDto>>> {
  const rb = new RequestBuilder(rootUrl, listCommunicationDeliveries.PATH, 'get');
  if (params) {
    rb.query('ruleId', params.ruleId, {});
    rb.query('status', params.status, {});
    rb.query('take', params.take, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<CommunicationDeliveryDto>>;
    })
  );
}

listCommunicationDeliveries.PATH = '/api/v1/communication-deliveries';
