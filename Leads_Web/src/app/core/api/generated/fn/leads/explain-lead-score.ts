/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { LeadScoreExplanation } from '../../models/lead-score-explanation';

export interface ExplainLeadScore$Params {
  id: string;
}

export function explainLeadScore(http: HttpClient, rootUrl: string, params: ExplainLeadScore$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadScoreExplanation>> {
  const rb = new RequestBuilder(rootUrl, explainLeadScore.PATH, 'get');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<LeadScoreExplanation>;
    })
  );
}

explainLeadScore.PATH = '/api/v1/admin/leads/{id}/score';
