/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

export interface ApiV1ContactsGet$Params {
  page?: number;
  pageSize?: number;

/**
 * Searches name
 */
  query?: string;
  companyId?: string;
  ownerId?: string;
  sortBy?: 'createdAt' | 'updatedAt' | 'name' | 'email' | 'phone' | 'whatsApp' | 'title' | 'companyId' | 'ownerUserId' | 'isPrimary';
  sortDir?: 'asc' | 'desc';
}

export function apiV1ContactsGet(http: HttpClient, rootUrl: string, params?: ApiV1ContactsGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, apiV1ContactsGet.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('query', params.query, {});
    rb.query('companyId', params.companyId, {});
    rb.query('ownerId', params.ownerId, {});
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

apiV1ContactsGet.PATH = '/api/v1/contacts';
