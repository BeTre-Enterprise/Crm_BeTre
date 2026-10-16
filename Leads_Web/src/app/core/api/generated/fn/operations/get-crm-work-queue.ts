/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { WorkQueueItemType } from '../../models/work-queue-item-type';
import { WorkQueueResponse } from '../../models/work-queue-response';
import { WorkQueueSeverity } from '../../models/work-queue-severity';

export interface GetCrmWorkQueue$Params {
  page?: number;
  pageSize?: number;
  type?: WorkQueueItemType;

/**
 * Drops everything below this severity from the page. Counts stay complete.
 */
  minSeverity?: WorkQueueSeverity;

/**
 * Optional owner override. Only Admin and Gestor Comercial may query another owner.
 */
  ownerId?: string | null;

/**
 * IANA time zone used to resolve "today". Defaults to the operation time zone.
 */
  timeZone?: string;
}

export function getCrmWorkQueue(http: HttpClient, rootUrl: string, params?: GetCrmWorkQueue$Params, context?: HttpContext): Observable<StrictHttpResponse<WorkQueueResponse>> {
  const rb = new RequestBuilder(rootUrl, getCrmWorkQueue.PATH, 'get');
  if (params) {
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('type', params.type, {});
    rb.query('minSeverity', params.minSeverity, {});
    rb.query('ownerId', params.ownerId, {});
    rb.query('timeZone', params.timeZone, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<WorkQueueResponse>;
    })
  );
}

getCrmWorkQueue.PATH = '/api/v1/crm/work-queue';
