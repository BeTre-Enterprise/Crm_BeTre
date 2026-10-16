/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialSourceDto } from '../../models/commercial-source-dto';

export interface GetCommercialSourceById$Params {
  id: string;
}

export function getCommercialSourceById(http: HttpClient, rootUrl: string, params: GetCommercialSourceById$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialSourceDto>> {
  const rb = new RequestBuilder(rootUrl, getCommercialSourceById.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommercialSourceDto>;
    })
  );
}

getCommercialSourceById.PATH = '/api/v1/commercial-sources/{id}';
