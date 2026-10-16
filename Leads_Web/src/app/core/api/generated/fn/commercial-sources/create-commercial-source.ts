/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialSourceCreateRequest } from '../../models/commercial-source-create-request';
import { CommercialSourceDto } from '../../models/commercial-source-dto';

export interface CreateCommercialSource$Params {
      body: CommercialSourceCreateRequest
}

export function createCommercialSource(http: HttpClient, rootUrl: string, params: CreateCommercialSource$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialSourceDto>> {
  const rb = new RequestBuilder(rootUrl, createCommercialSource.PATH, 'post');
  if (params) {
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

createCommercialSource.PATH = '/api/v1/commercial-sources';
