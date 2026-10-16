/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityBoardDto } from '../../models/opportunity-board-dto';

export interface GetOpportunityBoard$Params {
  ownerId?: string;
  categoryId?: string;
  sourceId?: string;
  companyId?: string;

/**
 * Only deals the caller is responsible for.
 */
  mine?: boolean;
  closeDateFrom?: string;
  closeDateTo?: string;

/**
 * Only deals past their stage's attention window.
 */
  stalled?: boolean;

/**
 * Only deals with no next conversation scheduled.
 */
  withoutNextActivity?: boolean;
  closeDateOverdue?: boolean;
  minDaysInStage?: number;

/**
 * Searches deal title and company name.
 */
  query?: string;

/**
 * How many cards each column returns (1-200, default 25). Metrics still cover the whole filtered set.
 */
  columnLimit?: number;
  sortBy?: 'updatedAt' | 'closeDate' | 'value' | 'aging' | 'probability';
  sortDir?: 'asc' | 'desc';
}

export function getOpportunityBoard(http: HttpClient, rootUrl: string, params?: GetOpportunityBoard$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityBoardDto>> {
  const rb = new RequestBuilder(rootUrl, getOpportunityBoard.PATH, 'get');
  if (params) {
    rb.query('ownerId', params.ownerId, {});
    rb.query('categoryId', params.categoryId, {});
    rb.query('sourceId', params.sourceId, {});
    rb.query('companyId', params.companyId, {});
    rb.query('mine', params.mine, {});
    rb.query('closeDateFrom', params.closeDateFrom, {});
    rb.query('closeDateTo', params.closeDateTo, {});
    rb.query('stalled', params.stalled, {});
    rb.query('withoutNextActivity', params.withoutNextActivity, {});
    rb.query('closeDateOverdue', params.closeDateOverdue, {});
    rb.query('minDaysInStage', params.minDaysInStage, {});
    rb.query('query', params.query, {});
    rb.query('columnLimit', params.columnLimit, {});
    rb.query('sortBy', params.sortBy, {});
    rb.query('sortDir', params.sortDir, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<OpportunityBoardDto>;
    })
  );
}

getOpportunityBoard.PATH = '/api/v1/opportunities/board';
