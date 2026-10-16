/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { deleteEstimate } from '../fn/estimates/delete-estimate';
import { DeleteEstimate$Params } from '../fn/estimates/delete-estimate';

@Injectable({ providedIn: 'root' })
export class EstimatesApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `deleteEstimate()` */
  static readonly DeleteEstimatePath = '/api/v1/estimates/{id}';

  /**
   * Soft delete estimate.
   *
   * Draft only. An approved estimate explains the price of the proposal that came out of it, so removing it would leave the proposal citing a number with no origin — clone it to build a new version instead.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteEstimate()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteEstimate$Response(params: DeleteEstimate$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteEstimate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Soft delete estimate.
   *
   * Draft only. An approved estimate explains the price of the proposal that came out of it, so removing it would leave the proposal citing a number with no origin — clone it to build a new version instead.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteEstimate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteEstimate(params: DeleteEstimate$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteEstimate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

}
