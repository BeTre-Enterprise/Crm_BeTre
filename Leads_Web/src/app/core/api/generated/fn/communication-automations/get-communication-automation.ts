/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { AutomationRuleDto } from '../../models/automation-rule-dto';

export interface GetCommunicationAutomation$Params {
  id: string;
}

export function getCommunicationAutomation(http: HttpClient, rootUrl: string, params: GetCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
  const rb = new RequestBuilder(rootUrl, getCommunicationAutomation.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<AutomationRuleDto>;
    })
  );
}

getCommunicationAutomation.PATH = '/api/v1/communication-automations/{id}';
