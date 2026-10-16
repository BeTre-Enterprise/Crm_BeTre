/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityCategoryDto } from '../../models/opportunity-category-dto';

export interface DeactivateOpportunityCategory$Params {
  id: string;
}

export function deactivateOpportunityCategory(http: HttpClient, rootUrl: string, params: DeactivateOpportunityCategory$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCategoryDto>> {
  const rb = new RequestBuilder(rootUrl, deactivateOpportunityCategory.PATH, 'post');
  if (params) {
    rb.path('id', params.id, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<OpportunityCategoryDto>;
    })
  );
}

deactivateOpportunityCategory.PATH = '/api/v1/opportunity-categories/{id}/deactivate';
