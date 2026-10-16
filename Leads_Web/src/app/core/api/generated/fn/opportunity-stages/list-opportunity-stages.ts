/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityStageDto } from '../../models/opportunity-stage-dto';

export interface ListOpportunityStages$Params {

/**
 * Returns only the stages still offered on new opportunities. The default keeps the full list, so an inactive stage still explains where past deals sat.
 */
  activeOnly?: boolean;
}

export function listOpportunityStages(http: HttpClient, rootUrl: string, params?: ListOpportunityStages$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityStageDto>>> {
  const rb = new RequestBuilder(rootUrl, listOpportunityStages.PATH, 'get');
  if (params) {
    rb.query('activeOnly', params.activeOnly, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<OpportunityStageDto>>;
    })
  );
}

listOpportunityStages.PATH = '/api/v1/opportunity-stages';
