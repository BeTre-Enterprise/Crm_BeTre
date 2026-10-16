/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { EstimateStatus } from '../../models/estimate-status';

export interface SearchEstimates$Params {
  page?: number;
  pageSize?: number;
  opportunityId?: string;
  status?: EstimateStatus;
  sortBy?: string;
  sortDir?: 'asc' | 'desc';
}

export function searchEstimates(http: HttpClient, rootUrl: string, params?: SearchEstimates$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, searchEstimates.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('opportunityId', params.opportunityId, {});
    rb.query('status', params.status, {});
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

searchEstimates.PATH = '/api/v1/estimates';
