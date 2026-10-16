/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialSourceDto } from '../../models/commercial-source-dto';

export interface ListCommercialSources$Params {
  activeOnly?: boolean;
}

export function listCommercialSources(http: HttpClient, rootUrl: string, params?: ListCommercialSources$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommercialSourceDto>>> {
  const rb = new RequestBuilder(rootUrl, listCommercialSources.PATH, 'get');
  if (params) {
    rb.query('activeOnly', params.activeOnly, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<CommercialSourceDto>>;
    })
  );
}

listCommercialSources.PATH = '/api/v1/commercial-sources';
