/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ImportantDateDto } from '../../models/important-date-dto';
import { ImportantDateUpsertRequest } from '../../models/important-date-upsert-request';

export interface UpdateImportantDate$Params {
  id: string;
      body: ImportantDateUpsertRequest
}

export function updateImportantDate(http: HttpClient, rootUrl: string, params: UpdateImportantDate$Params, context?: HttpContext): Observable<StrictHttpResponse<ImportantDateDto>> {
  const rb = new RequestBuilder(rootUrl, updateImportantDate.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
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

updateImportantDate.PATH = '/api/v1/important-dates/{id}';
