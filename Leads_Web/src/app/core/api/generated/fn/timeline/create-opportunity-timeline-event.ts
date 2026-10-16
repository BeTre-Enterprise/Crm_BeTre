/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityTimelineEventCreateRequest } from '../../models/opportunity-timeline-event-create-request';
import { OpportunityTimelineEventDto } from '../../models/opportunity-timeline-event-dto';

export interface CreateOpportunityTimelineEvent$Params {
  opportunityId: string;
      body: OpportunityTimelineEventCreateRequest
}

export function createOpportunityTimelineEvent(http: HttpClient, rootUrl: string, params: CreateOpportunityTimelineEvent$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityTimelineEventDto>> {
  const rb = new RequestBuilder(rootUrl, createOpportunityTimelineEvent.PATH, 'post');
  if (params) {
    rb.path('opportunityId', params.opportunityId, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<OpportunityTimelineEventDto>;
    })
  );
}

createOpportunityTimelineEvent.PATH = '/api/v1/opportunities/{opportunityId}/timeline-events';
