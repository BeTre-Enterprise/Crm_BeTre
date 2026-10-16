/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { AutomationRuleDto } from '../../models/automation-rule-dto';

export interface DeactivateCommunicationAutomation$Params {
  id: string;
}

export function deactivateCommunicationAutomation(http: HttpClient, rootUrl: string, params: DeactivateCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
  const rb = new RequestBuilder(rootUrl, deactivateCommunicationAutomation.PATH, 'post');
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

deactivateCommunicationAutomation.PATH = '/api/v1/communication-automations/{id}/deactivate';
