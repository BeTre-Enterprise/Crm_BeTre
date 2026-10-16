/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialSourceDto } from '../../models/commercial-source-dto';
import { CommercialSourceUpdateRequest } from '../../models/commercial-source-update-request';

export interface UpdateCommercialSource$Params {
  id: string;
      body: CommercialSourceUpdateRequest
}

export function updateCommercialSource(http: HttpClient, rootUrl: string, params: UpdateCommercialSource$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialSourceDto>> {
  const rb = new RequestBuilder(rootUrl, updateCommercialSource.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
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

updateCommercialSource.PATH = '/api/v1/commercial-sources/{id}';
