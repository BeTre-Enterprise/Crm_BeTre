/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { AutomationRuleDto } from '../../models/automation-rule-dto';

export interface ListCommunicationAutomations$Params {
  onlyActive?: boolean;
}

export function listCommunicationAutomations(http: HttpClient, rootUrl: string, params?: ListCommunicationAutomations$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<AutomationRuleDto>>> {
  const rb = new RequestBuilder(rootUrl, listCommunicationAutomations.PATH, 'get');
  if (params) {
    rb.query('onlyActive', params.onlyActive, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<AutomationRuleDto>>;
    })
  );
}

listCommunicationAutomations.PATH = '/api/v1/communication-automations';
