/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LgpdRetentionPolicyDto } from '../../models/lgpd-retention-policy-dto';

export interface ListLgpdRetentionPolicies$Params {
}

export function listLgpdRetentionPolicies(http: HttpClient, rootUrl: string, params?: ListLgpdRetentionPolicies$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<LgpdRetentionPolicyDto>>> {
  const rb = new RequestBuilder(rootUrl, listLgpdRetentionPolicies.PATH, 'get');
  if (params) {
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<LgpdRetentionPolicyDto>>;
    })
  );
}

listLgpdRetentionPolicies.PATH = '/api/v1/lgpd/retention-policies';
