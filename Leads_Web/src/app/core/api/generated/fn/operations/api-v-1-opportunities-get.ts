/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityStatus } from '../../models/opportunity-status';
import { PagedOpportunityList } from '../../models/paged-opportunity-list';

export interface ApiV1OpportunitiesGet$Params {
  page?: number;
  pageSize?: number;
  status?: OpportunityStatus;
  stageId?: string;
  companyId?: string;
  primaryContactId?: string;
  ownerId?: string;
  categoryId?: string;
  from?: string;
  to?: string;

/**
 * Searches title
 */
  query?: string;

/**
 * Only deals that stopped moving: open, and in the same stage for longer than that stage's attention window. Filtered in the database — pulling the whole list for the client to decide who is stalled works with three hundred deals and stops working with three thousand, which is exactly when the question matters.
 */
  stalled?: boolean;

/**
 * Only open deals with no next conversation scheduled.
 */
  withoutNextActivity?: boolean;

/**
 * Only open deals whose expected close date has already passed.
 */
  closeDateOverdue?: boolean;

/**
 * Only deals that have been in the current stage for at least this many days.
 */
  minDaysInStage?: number;
  sortBy?: 'createdAt' | 'updatedAt' | 'title' | 'company' | 'stage' | 'status' | 'expectedValue' | 'probability' | 'expectedCloseDate';
  sortDir?: 'asc' | 'desc';
}

export function apiV1OpportunitiesGet(http: HttpClient, rootUrl: string, params?: ApiV1OpportunitiesGet$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedOpportunityList>> {
  const rb = new RequestBuilder(rootUrl, apiV1OpportunitiesGet.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('status', params.status, {});
    rb.query('stageId', params.stageId, {});
    rb.query('companyId', params.companyId, {});
    rb.query('primaryContactId', params.primaryContactId, {});
    rb.query('ownerId', params.ownerId, {});
    rb.query('categoryId', params.categoryId, {});
    rb.query('from', params.from, {});
    rb.query('to', params.to, {});
    rb.query('query', params.query, {});
    rb.query('stalled', params.stalled, {});
    rb.query('withoutNextActivity', params.withoutNextActivity, {});
    rb.query('closeDateOverdue', params.closeDateOverdue, {});
    rb.query('minDaysInStage', params.minDaysInStage, {});
    rb.query('sortBy', params.sortBy, {});
    rb.query('sortDir', params.sortDir, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PagedOpportunityList>;
    })
  );
}

apiV1OpportunitiesGet.PATH = '/api/v1/opportunities';
