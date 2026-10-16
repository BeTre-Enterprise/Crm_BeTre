/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PagedUsers } from '../../models/paged-users';

export interface SearchUsers$Params {
  page?: number;
  pageSize?: number;
  query?: string | null;
  isActive?: boolean | null;
  role?: ('Admin' | 'GestorComercial' | 'Comercial' | 'Leitura') | null;
  sortBy?: 'createdAt' | 'updatedAt' | 'name' | 'email' | 'isActive';
  sortDir?: 'asc' | 'desc';
}

export function searchUsers(http: HttpClient, rootUrl: string, params?: SearchUsers$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedUsers>> {
  const rb = new RequestBuilder(rootUrl, searchUsers.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('query', params.query, {});
    rb.query('isActive', params.isActive, {});
    rb.query('role', params.role, {});
    rb.query('sortBy', params.sortBy, {});
    rb.query('sortDir', params.sortDir, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PagedUsers>;
    })
  );
}

searchUsers.PATH = '/api/v1/users';
