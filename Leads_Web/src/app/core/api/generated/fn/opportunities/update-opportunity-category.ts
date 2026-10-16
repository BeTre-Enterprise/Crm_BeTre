/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { OpportunityCategoryDto } from '../../models/opportunity-category-dto';
import { OpportunityCategoryRequest } from '../../models/opportunity-category-request';

export interface UpdateOpportunityCategory$Params {
  id: string;
      body: OpportunityCategoryRequest
}

export function updateOpportunityCategory(http: HttpClient, rootUrl: string, params: UpdateOpportunityCategory$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCategoryDto>> {
  const rb = new RequestBuilder(rootUrl, updateOpportunityCategory.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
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

updateOpportunityCategory.PATH = '/api/v1/opportunity-categories/{id}';
