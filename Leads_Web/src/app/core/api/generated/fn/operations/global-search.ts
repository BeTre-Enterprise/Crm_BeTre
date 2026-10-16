/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { GlobalSearchResponseDto } from '../../models/global-search-response-dto';

export interface GlobalSearch$Params {
  query: string;
  limit?: number;
}

export function globalSearch(http: HttpClient, rootUrl: string, params: GlobalSearch$Params, context?: HttpContext): Observable<StrictHttpResponse<GlobalSearchResponseDto>> {
  const rb = new RequestBuilder(rootUrl, globalSearch.PATH, 'get');
  if (params) {
    rb.query('query', params.query, {});
    rb.query('limit', params.limit, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<GlobalSearchResponseDto>;
    })
  );
}

globalSearch.PATH = '/api/v1/search';
