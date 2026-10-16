/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ImportantDateDto } from '../../models/important-date-dto';
import { ImportantDateUpsertRequest } from '../../models/important-date-upsert-request';

export interface AddCompanyImportantDate$Params {
  companyId: string;
      body: ImportantDateUpsertRequest
}

export function addCompanyImportantDate(http: HttpClient, rootUrl: string, params: AddCompanyImportantDate$Params, context?: HttpContext): Observable<StrictHttpResponse<ImportantDateDto>> {
  const rb = new RequestBuilder(rootUrl, addCompanyImportantDate.PATH, 'post');
  if (params) {
    rb.path('companyId', params.companyId, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<ImportantDateDto>;
    })
  );
}

addCompanyImportantDate.PATH = '/api/v1/companies/{companyId}/important-dates';
