/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CrmMyWorkDto } from '../../models/crm-my-work-dto';

export interface GetCrmMyWork$Params {

/**
 * Start of the UTC period used by period-based metrics.
 */
  from?: string | null;

/**
 * End of the UTC period used by period-based metrics.
 */
  to?: string | null;

/**
 * Optional owner override. Only Admin can query another owner.
 */
  ownerId?: string | null;
}

export function getCrmMyWork(http: HttpClient, rootUrl: string, params?: GetCrmMyWork$Params, context?: HttpContext): Observable<StrictHttpResponse<CrmMyWorkDto>> {
  const rb = new RequestBuilder(rootUrl, getCrmMyWork.PATH, 'get');
  if (params) {
    rb.query('from', params.from, {});
    rb.query('to', params.to, {});
    rb.query('ownerId', params.ownerId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CrmMyWorkDto>;
    })
  );
}

getCrmMyWork.PATH = '/api/v1/crm/my-work';
