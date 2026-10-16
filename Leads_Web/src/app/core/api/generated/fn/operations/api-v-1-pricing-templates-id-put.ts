/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PricingTemplateUpsertRequest } from '../../models/pricing-template-upsert-request';

export interface ApiV1PricingTemplatesIdPut$Params {
  id: string;
      body: PricingTemplateUpsertRequest
}

export function apiV1PricingTemplatesIdPut(http: HttpClient, rootUrl: string, params: ApiV1PricingTemplatesIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, apiV1PricingTemplatesIdPut.PATH, 'put');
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

apiV1PricingTemplatesIdPut.PATH = '/api/v1/pricing-templates/{id}';
