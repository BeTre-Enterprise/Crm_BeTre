/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ServiceCatalogCategory } from '../../models/service-catalog-category';

export interface ApiV1ServiceCatalogGet$Params {
  page?: number;
  pageSize?: number;
  query?: string;
  category?: ServiceCatalogCategory;
  isActive?: boolean;
  sortBy?: 'createdAt' | 'updatedAt' | 'code' | 'name' | 'category' | 'defaultUnit' | 'isActive';
  sortDir?: 'asc' | 'desc';
}

export function apiV1ServiceCatalogGet(http: HttpClient, rootUrl: string, params?: ApiV1ServiceCatalogGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, apiV1ServiceCatalogGet.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('query', params.query, {});
    rb.query('category', params.category, {});
    rb.query('isActive', params.isActive, {});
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

apiV1ServiceCatalogGet.PATH = '/api/v1/service-catalog';
