/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ImportantDateDto } from '../../models/important-date-dto';

export interface ListCompanyImportantDates$Params {
  companyId: string;
}

export function listCompanyImportantDates(http: HttpClient, rootUrl: string, params: ListCompanyImportantDates$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<ImportantDateDto>>> {
  const rb = new RequestBuilder(rootUrl, listCompanyImportantDates.PATH, 'get');
  if (params) {
    rb.path('companyId', params.companyId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<ImportantDateDto>>;
    })
  );
}

listCompanyImportantDates.PATH = '/api/v1/companies/{companyId}/important-dates';
