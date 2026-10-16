/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadAdminListItem } from '../../models/lead-admin-list-item';

export interface FindLeadsConvertedInto$Params {
  companyId?: string;
  contactId?: string;
  opportunityId?: string;
}

export function findLeadsConvertedInto(http: HttpClient, rootUrl: string, params?: FindLeadsConvertedInto$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<LeadAdminListItem>>> {
  const rb = new RequestBuilder(rootUrl, findLeadsConvertedInto.PATH, 'get');
  if (params) {
    rb.query('companyId', params.companyId, {});
    rb.query('contactId', params.contactId, {});
    rb.query('opportunityId', params.opportunityId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<LeadAdminListItem>>;
    })
  );
}

findLeadsConvertedInto.PATH = '/api/v1/admin/leads/converted-into';
