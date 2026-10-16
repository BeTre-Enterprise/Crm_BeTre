/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { DuplicateCandidatesResponse } from '../../models/duplicate-candidates-response';

export interface GetCompanyDuplicates$Params {
  companyId: string;
}

export function getCompanyDuplicates(http: HttpClient, rootUrl: string, params: GetCompanyDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
  const rb = new RequestBuilder(rootUrl, getCompanyDuplicates.PATH, 'get');
  if (params) {
    rb.query('companyId', params.companyId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<DuplicateCandidatesResponse>;
    })
  );
}

getCompanyDuplicates.PATH = '/api/v1/companies/duplicates';
