/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ServiceCatalogUpsertRequest } from '../../models/service-catalog-upsert-request';

export interface ApiV1ServiceCatalogIdPut$Params {
  id: string;
      body: ServiceCatalogUpsertRequest
}

export function apiV1ServiceCatalogIdPut(http: HttpClient, rootUrl: string, params: ApiV1ServiceCatalogIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, apiV1ServiceCatalogIdPut.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'text', accept: '*/*', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return (r as HttpResponse<any>).clone({ body: undefined }) as StrictHttpResponse<void>;
    })
  );
}

apiV1ServiceCatalogIdPut.PATH = '/api/v1/service-catalog/{id}';
