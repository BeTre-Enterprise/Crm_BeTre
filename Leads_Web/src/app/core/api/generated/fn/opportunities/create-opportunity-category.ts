/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityCategoryDto } from '../../models/opportunity-category-dto';
import { OpportunityCategoryRequest } from '../../models/opportunity-category-request';

export interface CreateOpportunityCategory$Params {
      body: OpportunityCategoryRequest
}

export function createOpportunityCategory(http: HttpClient, rootUrl: string, params: CreateOpportunityCategory$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCategoryDto>> {
  const rb = new RequestBuilder(rootUrl, createOpportunityCategory.PATH, 'post');
  if (params) {
    rb.body(params.body, 'application/json');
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

createOpportunityCategory.PATH = '/api/v1/opportunity-categories';
