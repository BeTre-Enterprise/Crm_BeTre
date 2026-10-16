/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

export interface DeleteLeadDisqualificationReason$Params {
  id: string;

/**
 * Why the row is being removed. Required, and recorded in the audit log: the row itself disappears, so this is what remains to answer "why is it gone?". Checked after the usage guard — asking for a justification only to then answer "it is in use" would make the user write it for nothing.
 */
  reason: string;
}

export function deleteLeadDisqualificationReason(http: HttpClient, rootUrl: string, params: DeleteLeadDisqualificationReason$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
  const rb = new RequestBuilder(rootUrl, deleteLeadDisqualificationReason.PATH, 'delete');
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

deleteLeadDisqualificationReason.PATH = '/api/v1/lead-disqualification-reasons/{id}';
