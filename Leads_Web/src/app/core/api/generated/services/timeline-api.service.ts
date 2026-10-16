/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { createOpportunityTimelineEvent } from '../fn/timeline/create-opportunity-timeline-event';
import { CreateOpportunityTimelineEvent$Params } from '../fn/timeline/create-opportunity-timeline-event';
import { OpportunityTimelineEventDto } from '../models/opportunity-timeline-event-dto';

@Injectable({ providedIn: 'root' })
export class TimelineApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `createOpportunityTimelineEvent()` */
  static readonly CreateOpportunityTimelineEventPath = '/api/v1/opportunities/{opportunityId}/timeline-events';

  /**
   * Create manual opportunity timeline event.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createOpportunityTimelineEvent()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityTimelineEvent$Response(params: CreateOpportunityTimelineEvent$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityTimelineEventDto>> {
    const obs = createOpportunityTimelineEvent(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create manual opportunity timeline event.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createOpportunityTimelineEvent$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityTimelineEvent(params: CreateOpportunityTimelineEvent$Params, context?: HttpContext): Observable<OpportunityTimelineEventDto> {
    const resp = this.createOpportunityTimelineEvent$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityTimelineEventDto>): OpportunityTimelineEventDto => r.body)
    );
  }

}
