/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ActivityDateScope } from '../../models/activity-date-scope';
import { ActivityOutcome } from '../../models/activity-outcome';
import { ActivityPriority } from '../../models/activity-priority';
import { ActivityStatus } from '../../models/activity-status';
import { ActivityType } from '../../models/activity-type';

export interface ApiV1ActivitiesGet$Params {
  page?: number;
  pageSize?: number;
  type?: ActivityType;
  status?: ActivityStatus;
  priority?: ActivityPriority;
  outcome?: ActivityOutcome;

/**
 * Legacy alias for `scope=Overdue`. When `scope` is also sent, `scope` wins.
 */
  overdue?: boolean;
  scope?: ActivityDateScope;

/**
 * IANA time zone used to resolve `scope=Today`. Defaults to the operation time zone.
 */
  timeZone?: string;
  ownerId?: string;
  companyId?: string;
  contactId?: string;
  opportunityId?: string;
  leadId?: string;
  from?: string;
  to?: string;
  sortBy?: 'createdAt' | 'updatedAt' | 'type' | 'subject' | 'status' | 'occurredAt' | 'dueAt' | 'startAt' | 'priority' | 'completedAt';
  sortDir?: 'asc' | 'desc';
}

export function apiV1ActivitiesGet(http: HttpClient, rootUrl: string, params?: ApiV1ActivitiesGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, apiV1ActivitiesGet.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('type', params.type, {});
    rb.query('status', params.status, {});
    rb.query('priority', params.priority, {});
    rb.query('outcome', params.outcome, {});
    rb.query('overdue', params.overdue, {});
    rb.query('scope', params.scope, {});
    rb.query('timeZone', params.timeZone, {});
    rb.query('ownerId', params.ownerId, {});
    rb.query('companyId', params.companyId, {});
    rb.query('contactId', params.contactId, {});
    rb.query('opportunityId', params.opportunityId, {});
    rb.query('leadId', params.leadId, {});
    rb.query('from', params.from, {});
    rb.query('to', params.to, {});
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

apiV1ActivitiesGet.PATH = '/api/v1/activities';
