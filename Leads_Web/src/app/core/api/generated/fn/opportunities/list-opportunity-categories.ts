/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityCategoryDto } from '../../models/opportunity-category-dto';

export interface ListOpportunityCategories$Params {
  activeOnly?: boolean;
}

export function listOpportunityCategories(http: HttpClient, rootUrl: string, params?: ListOpportunityCategories$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityCategoryDto>>> {
  const rb = new RequestBuilder(rootUrl, listOpportunityCategories.PATH, 'get');
  if (params) {
    rb.query('activeOnly', params.activeOnly, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<Array<OpportunityCategoryDto>>;
    })
  );
}

listOpportunityCategories.PATH = '/api/v1/opportunity-categories';
