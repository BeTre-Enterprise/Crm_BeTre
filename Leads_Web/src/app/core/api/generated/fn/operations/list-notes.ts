/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PagedNotes } from '../../models/paged-notes';

export interface ListNotes$Params {
  entityType: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal';
  entityId: string;
  page?: number;
  pageSize?: number;
}

export function listNotes(http: HttpClient, rootUrl: string, params: ListNotes$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedNotes>> {
  const rb = new RequestBuilder(rootUrl, listNotes.PATH, 'get');
  if (params) {
    rb.query('entityType', params.entityType, {});
    rb.query('entityId', params.entityId, {});
    rb.query('page', params.page, {});
    rb.query('pageSize', params.pageSize, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PagedNotes>;
    })
  );
}

listNotes.PATH = '/api/v1/notes';
