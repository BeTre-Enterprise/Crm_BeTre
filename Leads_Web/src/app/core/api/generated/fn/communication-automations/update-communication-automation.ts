/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { AutomationRuleDto } from '../../models/automation-rule-dto';
import { AutomationRuleUpsertRequest } from '../../models/automation-rule-upsert-request';

export interface UpdateCommunicationAutomation$Params {
  id: string;
      body: AutomationRuleUpsertRequest
}

export function updateCommunicationAutomation(http: HttpClient, rootUrl: string, params: UpdateCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
  const rb = new RequestBuilder(rootUrl, updateCommunicationAutomation.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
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

updateCommunicationAutomation.PATH = '/api/v1/communication-automations/{id}';
