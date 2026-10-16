/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

export interface ApiV1RateCardGet$Params {
  page?: number;
  pageSize?: number;
  laborRoleId?: string;
  currency?: string;
  referenceDate?: string;
  sortBy?: 'createdAt' | 'laborRoleId' | 'laborRoleName' | 'hourlyRate' | 'currency' | 'validFrom' | 'validTo';
  sortDir?: 'asc' | 'desc';
}

export function apiV1RateCardGet(http: HttpClient, rootUrl: string, params?: ApiV1RateCardGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, apiV1RateCardGet.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('laborRoleId', params.laborRoleId, {});
    rb.query('currency', params.currency, {});
    rb.query('referenceDate', params.referenceDate, {});
    rb.query('sortBy', params.sortBy, {});
    rb.query('sortDir', params.sortDir, {});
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

apiV1RateCardGet.PATH = '/api/v1/rate-card';
