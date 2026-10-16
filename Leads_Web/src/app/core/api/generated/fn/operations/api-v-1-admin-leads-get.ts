/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadPriority } from '../../models/lead-priority';
import { LeadStatus } from '../../models/lead-status';
import { PagedLeadAdminList } from '../../models/paged-lead-admin-list';

export interface ApiV1AdminLeadsGet$Params {
  page?: number;
  pageSize?: number;
  status?: LeadStatus;
  from?: string;
  to?: string;
  source?: string;
  service?: string;
  company?: string;
  ownerId?: string;

/**
 * Only leads with no owner. Not expressible with `ownerId`: an absent id means "any owner", not "none".
 */
  unassigned?: boolean;

/**
 * Structured commercial source. Different filter from `source`, which searches the raw text the person typed.
 */
  sourceId?: string;
  priority?: LeadPriority;

/**
 * Minimum score, to separate the queue worth working today.
 */
  minScore?: number;

/**
 * Leads with no interaction for at least this many days. Counts the lead's own age too: one that arrived ten minutes ago has not gone cold.
 */
  staleForDays?: number;
  sortBy?: 'createdAt' | 'updatedAt' | 'name' | 'email' | 'company' | 'service' | 'source' | 'status' | 'priority' | 'score';
  sortDir?: 'asc' | 'desc';
}

export function apiV1AdminLeadsGet(http: HttpClient, rootUrl: string, params?: ApiV1AdminLeadsGet$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedLeadAdminList>> {
  const rb = new RequestBuilder(rootUrl, apiV1AdminLeadsGet.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('status', params.status, {});
    rb.query('from', params.from, {});
    rb.query('to', params.to, {});
    rb.query('source', params.source, {});
    rb.query('service', params.service, {});
    rb.query('company', params.company, {});
    rb.query('ownerId', params.ownerId, {});
    rb.query('unassigned', params.unassigned, {});
    rb.query('sourceId', params.sourceId, {});
    rb.query('priority', params.priority, {});
    rb.query('minScore', params.minScore, {});
    rb.query('staleForDays', params.staleForDays, {});
    rb.query('sortBy', params.sortBy, {});
    rb.query('sortDir', params.sortDir, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PagedLeadAdminList>;
    })
  );
}

apiV1AdminLeadsGet.PATH = '/api/v1/admin/leads';
