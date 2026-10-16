/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CrmOverviewDto } from '../../models/crm-overview-dto';

export interface GetCrmOverview$Params {

/**
 * Start of the UTC period used by period-based metrics.
 */
  from?: string | null;

/**
 * End of the UTC period used by period-based metrics.
 */
  to?: string | null;

/**
 * Optional owner filter applied to owner-aware modules.
 */
  ownerId?: string | null;
}

export function getCrmOverview(http: HttpClient, rootUrl: string, params?: GetCrmOverview$Params, context?: HttpContext): Observable<StrictHttpResponse<CrmOverviewDto>> {
  const rb = new RequestBuilder(rootUrl, getCrmOverview.PATH, 'get');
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
      return r as StrictHttpResponse<CrmOverviewDto>;
    })
  );
}

getCrmOverview.PATH = '/api/v1/crm/overview';
