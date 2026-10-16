/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

export interface DeleteServiceCatalogItem$Params {
  id: string;

/**
 * Why the item is being removed. Recorded in the audit log.
 */
  reason: string;
}

export function deleteServiceCatalogItem(http: HttpClient, rootUrl: string, params: DeleteServiceCatalogItem$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, deleteServiceCatalogItem.PATH, 'delete');
  if (params) {
    rb.path('id', params.id, {});
    rb.query('reason', params.reason, {});
  }

  return http.request(
    rb.build({ responseType: 'text', accept: '*/*', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return (r as HttpResponse<any>).clone({ body: undefined }) as StrictHttpResponse<void>;
    })
  );
}

deleteServiceCatalogItem.PATH = '/api/v1/service-catalog/{id}';
