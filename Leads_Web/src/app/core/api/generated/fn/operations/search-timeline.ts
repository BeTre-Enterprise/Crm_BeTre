/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PagedTimelineItems } from '../../models/paged-timeline-items';

export interface SearchTimeline$Params {
  entityType: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal';
  entityId: string;
  eventType?: string | null;
  channel?: string | null;

/**
 * Only events from this moment on.
 */
  from?: string;

/**
 * Only events up to this moment. An inverted window is refused, not silently empty.
 */
  to?: string;

/**
 * Roll-up. True (default) answers "what happened in this account", including the contacts and deals attached to it; false answers "what changed in this record".
 */
  includeRelated?: boolean;
  page?: number;
  pageSize?: number;
}

export function searchTimeline(http: HttpClient, rootUrl: string, params: SearchTimeline$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedTimelineItems>> {
  const rb = new RequestBuilder(rootUrl, searchTimeline.PATH, 'get');
  if (params) {
    rb.query('entityType', params.entityType, {});
    rb.query('entityId', params.entityId, {});
    rb.query('eventType', params.eventType, {});
    rb.query('channel', params.channel, {});
    rb.query('from', params.from, {});
    rb.query('to', params.to, {});
    rb.query('includeRelated', params.includeRelated, {});
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PagedTimelineItems>;
    })
  );
}

searchTimeline.PATH = '/api/v1/timeline';
