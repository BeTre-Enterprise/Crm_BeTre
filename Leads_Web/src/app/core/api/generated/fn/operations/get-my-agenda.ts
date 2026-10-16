/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { MyAgendaFilter } from '../../models/my-agenda-filter';
import { MyAgendaResponse } from '../../models/my-agenda-response';

export interface GetMyAgenda$Params {
  filter?: MyAgendaFilter;
  page?: number;
  pageSize?: number;
  from?: string;
  to?: string;
  ownerId?: string;
  timeZone?: string;
}

export function getMyAgenda(http: HttpClient, rootUrl: string, params?: GetMyAgenda$Params, context?: HttpContext): Observable<StrictHttpResponse<MyAgendaResponse>> {
  const rb = new RequestBuilder(rootUrl, getMyAgenda.PATH, 'get');
  if (params) {
    rb.query('filter', params.filter, {});
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
    rb.query('from', params.from, {});
    rb.query('to', params.to, {});
    rb.query('ownerId', params.ownerId, {});
    rb.query('timeZone', params.timeZone, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<MyAgendaResponse>;
    })
  );
}

getMyAgenda.PATH = '/api/v1/activities/my-agenda';
