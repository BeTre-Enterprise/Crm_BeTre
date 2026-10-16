/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

export interface ApiV1RateCardCurrentGet$Params {
  laborRoleId: string;
  referenceDate?: string | null;
  currency?: string;
}

export function apiV1RateCardCurrentGet(http: HttpClient, rootUrl: string, params: ApiV1RateCardCurrentGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, apiV1RateCardCurrentGet.PATH, 'get');
  if (params) {
    rb.query('laborRoleId', params.laborRoleId, {});
    rb.query('referenceDate', params.referenceDate, {});
    rb.query('currency', params.currency, {});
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

apiV1RateCardCurrentGet.PATH = '/api/v1/rate-card/current';
