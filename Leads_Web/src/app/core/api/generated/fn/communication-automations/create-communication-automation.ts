/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { AutomationRuleDto } from '../../models/automation-rule-dto';
import { AutomationRuleUpsertRequest } from '../../models/automation-rule-upsert-request';

export interface CreateCommunicationAutomation$Params {
      body: AutomationRuleUpsertRequest
}

export function createCommunicationAutomation(http: HttpClient, rootUrl: string, params: CreateCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
  const rb = new RequestBuilder(rootUrl, createCommunicationAutomation.PATH, 'post');
  if (params) {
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

createCommunicationAutomation.PATH = '/api/v1/communication-automations';
