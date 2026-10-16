/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { activateOpportunityStage } from '../fn/opportunity-stages/activate-opportunity-stage';
import { ActivateOpportunityStage$Params } from '../fn/opportunity-stages/activate-opportunity-stage';
import { createOpportunityStage } from '../fn/opportunity-stages/create-opportunity-stage';
import { CreateOpportunityStage$Params } from '../fn/opportunity-stages/create-opportunity-stage';
import { deactivateOpportunityStage } from '../fn/opportunity-stages/deactivate-opportunity-stage';
import { DeactivateOpportunityStage$Params } from '../fn/opportunity-stages/deactivate-opportunity-stage';
import { deleteOpportunityStage } from '../fn/opportunity-stages/delete-opportunity-stage';
import { DeleteOpportunityStage$Params } from '../fn/opportunity-stages/delete-opportunity-stage';
import { getOpportunityStageById } from '../fn/opportunity-stages/get-opportunity-stage-by-id';
import { GetOpportunityStageById$Params } from '../fn/opportunity-stages/get-opportunity-stage-by-id';
import { listOpportunityStages } from '../fn/opportunity-stages/list-opportunity-stages';
import { ListOpportunityStages$Params } from '../fn/opportunity-stages/list-opportunity-stages';
import { OpportunityStageDto } from '../models/opportunity-stage-dto';
import { reorderOpportunityStages } from '../fn/opportunity-stages/reorder-opportunity-stages';
import { ReorderOpportunityStages$Params } from '../fn/opportunity-stages/reorder-opportunity-stages';
import { updateOpportunityStage } from '../fn/opportunity-stages/update-opportunity-stage';
import { UpdateOpportunityStage$Params } from '../fn/opportunity-stages/update-opportunity-stage';

@Injectable({ providedIn: 'root' })
export class OpportunityStagesApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listOpportunityStages()` */
  static readonly ListOpportunityStagesPath = '/api/v1/opportunity-stages';

  /**
   * List opportunity stages.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listOpportunityStages()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityStages$Response(params?: ListOpportunityStages$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityStageDto>>> {
    const obs = listOpportunityStages(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List opportunity stages.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listOpportunityStages$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityStages(params?: ListOpportunityStages$Params, context?: HttpContext): Observable<Array<OpportunityStageDto>> {
    const resp = this.listOpportunityStages$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<OpportunityStageDto>>): Array<OpportunityStageDto> => r.body)
    );
  }

  /** Path part for operation `createOpportunityStage()` */
  static readonly CreateOpportunityStagePath = '/api/v1/opportunity-stages';

  /**
   * Create opportunity stage.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createOpportunityStage()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityStage$Response(params: CreateOpportunityStage$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStageDto>> {
    const obs = createOpportunityStage(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create opportunity stage.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createOpportunityStage$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityStage(params: CreateOpportunityStage$Params, context?: HttpContext): Observable<OpportunityStageDto> {
    const resp = this.createOpportunityStage$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityStageDto>): OpportunityStageDto => r.body)
    );
  }

  /** Path part for operation `getOpportunityStageById()` */
  static readonly GetOpportunityStageByIdPath = '/api/v1/opportunity-stages/{id}';

  /**
   * Get opportunity stage by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getOpportunityStageById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityStageById$Response(params: GetOpportunityStageById$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStageDto>> {
    const obs = getOpportunityStageById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get opportunity stage by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getOpportunityStageById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityStageById(params: GetOpportunityStageById$Params, context?: HttpContext): Observable<OpportunityStageDto> {
    const resp = this.getOpportunityStageById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityStageDto>): OpportunityStageDto => r.body)
    );
  }

  /** Path part for operation `updateOpportunityStage()` */
  static readonly UpdateOpportunityStagePath = '/api/v1/opportunity-stages/{id}';

  /**
   * Update opportunity stage.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateOpportunityStage()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityStage$Response(params: UpdateOpportunityStage$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStageDto>> {
    const obs = updateOpportunityStage(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update opportunity stage.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateOpportunityStage$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityStage(params: UpdateOpportunityStage$Params, context?: HttpContext): Observable<OpportunityStageDto> {
    const resp = this.updateOpportunityStage$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityStageDto>): OpportunityStageDto => r.body)
    );
  }

  /** Path part for operation `deleteOpportunityStage()` */
  static readonly DeleteOpportunityStagePath = '/api/v1/opportunity-stages/{id}';

  /**
   * Delete opportunity stage.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted opportunity still points at the row in the database, and it covers three dependencies: opportunities, stage history and commercial timeline events (which carry the stage id in their metadata). A stage nobody currently sits in can still explain where the funnel went.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteOpportunityStage()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunityStage$Response(params: DeleteOpportunityStage$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteOpportunityStage(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete opportunity stage.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted opportunity still points at the row in the database, and it covers three dependencies: opportunities, stage history and commercial timeline events (which carry the stage id in their metadata). A stage nobody currently sits in can still explain where the funnel went.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteOpportunityStage$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunityStage(params: DeleteOpportunityStage$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteOpportunityStage$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `deactivateOpportunityStage()` */
  static readonly DeactivateOpportunityStagePath = '/api/v1/opportunity-stages/{id}/deactivate';

  /**
   * Deactivate opportunity stage.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateOpportunityStage()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateOpportunityStage$Response(params: DeactivateOpportunityStage$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStageDto>> {
    const obs = deactivateOpportunityStage(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate opportunity stage.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateOpportunityStage$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateOpportunityStage(params: DeactivateOpportunityStage$Params, context?: HttpContext): Observable<OpportunityStageDto> {
    const resp = this.deactivateOpportunityStage$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityStageDto>): OpportunityStageDto => r.body)
    );
  }

  /** Path part for operation `reorderOpportunityStages()` */
  static readonly ReorderOpportunityStagesPath = '/api/v1/opportunity-stages/reorder';

  /**
   * Reorder opportunity stages.
   *
   * Persists all stages in the supplied order and normalizes sortOrder to a sequential range starting at 1.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `reorderOpportunityStages()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  reorderOpportunityStages$Response(params: ReorderOpportunityStages$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityStageDto>>> {
    const obs = reorderOpportunityStages(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reorder opportunity stages.
   *
   * Persists all stages in the supplied order and normalizes sortOrder to a sequential range starting at 1.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `reorderOpportunityStages$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  reorderOpportunityStages(params: ReorderOpportunityStages$Params, context?: HttpContext): Observable<Array<OpportunityStageDto>> {
    const resp = this.reorderOpportunityStages$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<OpportunityStageDto>>): Array<OpportunityStageDto> => r.body)
    );
  }

  /** Path part for operation `activateOpportunityStage()` */
  static readonly ActivateOpportunityStagePath = '/api/v1/opportunity-stages/{id}/activate';

  /**
   * Activate opportunity stage.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `activateOpportunityStage()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateOpportunityStage$Response(params: ActivateOpportunityStage$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStageDto>> {
    const obs = activateOpportunityStage(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Activate opportunity stage.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `activateOpportunityStage$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateOpportunityStage(params: ActivateOpportunityStage$Params, context?: HttpContext): Observable<OpportunityStageDto> {
    const resp = this.activateOpportunityStage$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityStageDto>): OpportunityStageDto => r.body)
    );
  }

}
