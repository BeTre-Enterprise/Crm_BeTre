/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PagedAuditLogs } from '../../models/paged-audit-logs';

export interface SearchAuditLogs$Params {
  page?: number;
  pageSize?: number;
  entityType?: string;
  entityId?: string;
  actorUserId?: string;
  from?: string;
  to?: string;
  action?: string;
  sortBy?: string;
  sortDir?: 'asc' | 'desc';
}

export function searchAuditLogs(http: HttpClient, rootUrl: string, params?: SearchAuditLogs$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedAuditLogs>> {
  const rb = new RequestBuilder(rootUrl, searchAuditLogs.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('entityType', params.entityType, {});
    rb.query('entityId', params.entityId, {});
    rb.query('actorUserId', params.actorUserId, {});
    rb.query('from', params.from, {});
    rb.query('to', params.to, {});
    rb.query('action', params.action, {});
    rb.query('sortBy', params.sortBy, {});
    rb.query('sortDir', params.sortDir, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PagedAuditLogs>;
    })
  );
}

searchAuditLogs.PATH = '/api/v1/audit-logs';
