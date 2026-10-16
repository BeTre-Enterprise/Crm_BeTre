/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CompanyOverview } from '../../models/company-overview';

export interface GetCompanyOverview$Params {
  id: string;
}

export function getCompanyOverview(http: HttpClient, rootUrl: string, params: GetCompanyOverview$Params, context?: HttpContext): Observable<StrictHttpResponse<CompanyOverview>> {
  const rb = new RequestBuilder(rootUrl, getCompanyOverview.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CompanyOverview>;
    })
  );
}

getCompanyOverview.PATH = '/api/v1/companies/{id}/overview';
