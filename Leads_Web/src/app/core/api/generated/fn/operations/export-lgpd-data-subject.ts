/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { DataSubjectExportResponse } from '../../models/data-subject-export-response';

export interface ExportLgpdDataSubject$Params {
  email: string;
}

export function exportLgpdDataSubject(http: HttpClient, rootUrl: string, params: ExportLgpdDataSubject$Params, context?: HttpContext): Observable<StrictHttpResponse<DataSubjectExportResponse>> {
  const rb = new RequestBuilder(rootUrl, exportLgpdDataSubject.PATH, 'get');
  if (params) {
    rb.query('email', params.email, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<DataSubjectExportResponse>;
    })
  );
}

exportLgpdDataSubject.PATH = '/api/v1/lgpd/data-subjects/export';
