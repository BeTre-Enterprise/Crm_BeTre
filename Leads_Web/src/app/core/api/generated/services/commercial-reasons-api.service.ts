/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { activateLeadDisqualificationReason } from '../fn/commercial-reasons/activate-lead-disqualification-reason';
import { ActivateLeadDisqualificationReason$Params } from '../fn/commercial-reasons/activate-lead-disqualification-reason';
import { activateOpportunityLossReason } from '../fn/commercial-reasons/activate-opportunity-loss-reason';
import { ActivateOpportunityLossReason$Params } from '../fn/commercial-reasons/activate-opportunity-loss-reason';
import { CommercialReasonDto } from '../models/commercial-reason-dto';
import { createLeadDisqualificationReason } from '../fn/commercial-reasons/create-lead-disqualification-reason';
import { CreateLeadDisqualificationReason$Params } from '../fn/commercial-reasons/create-lead-disqualification-reason';
import { createOpportunityLossReason } from '../fn/commercial-reasons/create-opportunity-loss-reason';
import { CreateOpportunityLossReason$Params } from '../fn/commercial-reasons/create-opportunity-loss-reason';
import { deactivateLeadDisqualificationReason } from '../fn/commercial-reasons/deactivate-lead-disqualification-reason';
import { DeactivateLeadDisqualificationReason$Params } from '../fn/commercial-reasons/deactivate-lead-disqualification-reason';
import { deactivateOpportunityLossReason } from '../fn/commercial-reasons/deactivate-opportunity-loss-reason';
import { DeactivateOpportunityLossReason$Params } from '../fn/commercial-reasons/deactivate-opportunity-loss-reason';
import { deleteLeadDisqualificationReason } from '../fn/commercial-reasons/delete-lead-disqualification-reason';
import { DeleteLeadDisqualificationReason$Params } from '../fn/commercial-reasons/delete-lead-disqualification-reason';
import { deleteOpportunityLossReason } from '../fn/commercial-reasons/delete-opportunity-loss-reason';
import { DeleteOpportunityLossReason$Params } from '../fn/commercial-reasons/delete-opportunity-loss-reason';
import { getLeadDisqualificationReasonById } from '../fn/commercial-reasons/get-lead-disqualification-reason-by-id';
import { GetLeadDisqualificationReasonById$Params } from '../fn/commercial-reasons/get-lead-disqualification-reason-by-id';
import { getOpportunityLossReasonById } from '../fn/commercial-reasons/get-opportunity-loss-reason-by-id';
import { GetOpportunityLossReasonById$Params } from '../fn/commercial-reasons/get-opportunity-loss-reason-by-id';
import { listLeadDisqualificationReasons } from '../fn/commercial-reasons/list-lead-disqualification-reasons';
import { ListLeadDisqualificationReasons$Params } from '../fn/commercial-reasons/list-lead-disqualification-reasons';
import { listOpportunityLossReasons } from '../fn/commercial-reasons/list-opportunity-loss-reasons';
import { ListOpportunityLossReasons$Params } from '../fn/commercial-reasons/list-opportunity-loss-reasons';
import { updateLeadDisqualificationReason } from '../fn/commercial-reasons/update-lead-disqualification-reason';
import { UpdateLeadDisqualificationReason$Params } from '../fn/commercial-reasons/update-lead-disqualification-reason';
import { updateOpportunityLossReason } from '../fn/commercial-reasons/update-opportunity-loss-reason';
import { UpdateOpportunityLossReason$Params } from '../fn/commercial-reasons/update-opportunity-loss-reason';

@Injectable({ providedIn: 'root' })
export class CommercialReasonsApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listOpportunityLossReasons()` */
  static readonly ListOpportunityLossReasonsPath = '/api/v1/opportunity-loss-reasons';

  /**
   * List opportunity loss reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listOpportunityLossReasons()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityLossReasons$Response(params?: ListOpportunityLossReasons$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommercialReasonDto>>> {
    const obs = listOpportunityLossReasons(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List opportunity loss reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listOpportunityLossReasons$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityLossReasons(params?: ListOpportunityLossReasons$Params, context?: HttpContext): Observable<Array<CommercialReasonDto>> {
    const resp = this.listOpportunityLossReasons$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<CommercialReasonDto>>): Array<CommercialReasonDto> => r.body)
    );
  }

  /** Path part for operation `createOpportunityLossReason()` */
  static readonly CreateOpportunityLossReasonPath = '/api/v1/opportunity-loss-reasons';

  /**
   * Create opportunity loss reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createOpportunityLossReason()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityLossReason$Response(params: CreateOpportunityLossReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = createOpportunityLossReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create opportunity loss reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createOpportunityLossReason$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityLossReason(params: CreateOpportunityLossReason$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.createOpportunityLossReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `getOpportunityLossReasonById()` */
  static readonly GetOpportunityLossReasonByIdPath = '/api/v1/opportunity-loss-reasons/{id}';

  /**
   * Get opportunity loss reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getOpportunityLossReasonById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityLossReasonById$Response(params: GetOpportunityLossReasonById$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = getOpportunityLossReasonById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get opportunity loss reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getOpportunityLossReasonById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityLossReasonById(params: GetOpportunityLossReasonById$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.getOpportunityLossReasonById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `updateOpportunityLossReason()` */
  static readonly UpdateOpportunityLossReasonPath = '/api/v1/opportunity-loss-reasons/{id}';

  /**
   * Update opportunity loss reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateOpportunityLossReason()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityLossReason$Response(params: UpdateOpportunityLossReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = updateOpportunityLossReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update opportunity loss reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateOpportunityLossReason$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityLossReason(params: UpdateOpportunityLossReason$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.updateOpportunityLossReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `deleteOpportunityLossReason()` */
  static readonly DeleteOpportunityLossReasonPath = '/api/v1/opportunity-loss-reasons/{id}';

  /**
   * Delete opportunity loss reason.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted opportunity still points at the row in the database.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteOpportunityLossReason()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunityLossReason$Response(params: DeleteOpportunityLossReason$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteOpportunityLossReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete opportunity loss reason.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted opportunity still points at the row in the database.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteOpportunityLossReason$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunityLossReason(params: DeleteOpportunityLossReason$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteOpportunityLossReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `deactivateOpportunityLossReason()` */
  static readonly DeactivateOpportunityLossReasonPath = '/api/v1/opportunity-loss-reasons/{id}/deactivate';

  /**
   * Deactivate opportunity loss reason.
   *
   * Stops offering the reason on new closures. Records already pointing at it keep pointing: a reason that explains last year's losses is never deleted.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateOpportunityLossReason()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateOpportunityLossReason$Response(params: DeactivateOpportunityLossReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = deactivateOpportunityLossReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate opportunity loss reason.
   *
   * Stops offering the reason on new closures. Records already pointing at it keep pointing: a reason that explains last year's losses is never deleted.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateOpportunityLossReason$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateOpportunityLossReason(params: DeactivateOpportunityLossReason$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.deactivateOpportunityLossReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `activateOpportunityLossReason()` */
  static readonly ActivateOpportunityLossReasonPath = '/api/v1/opportunity-loss-reasons/{id}/activate';

  /**
   * Reactivate opportunity loss reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `activateOpportunityLossReason()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateOpportunityLossReason$Response(params: ActivateOpportunityLossReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = activateOpportunityLossReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reactivate opportunity loss reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `activateOpportunityLossReason$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateOpportunityLossReason(params: ActivateOpportunityLossReason$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.activateOpportunityLossReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `listLeadDisqualificationReasons()` */
  static readonly ListLeadDisqualificationReasonsPath = '/api/v1/lead-disqualification-reasons';

  /**
   * List lead disqualification reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listLeadDisqualificationReasons()` instead.
   *
   * This method doesn't expect any request body.
   */
  listLeadDisqualificationReasons$Response(params?: ListLeadDisqualificationReasons$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommercialReasonDto>>> {
    const obs = listLeadDisqualificationReasons(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List lead disqualification reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listLeadDisqualificationReasons$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listLeadDisqualificationReasons(params?: ListLeadDisqualificationReasons$Params, context?: HttpContext): Observable<Array<CommercialReasonDto>> {
    const resp = this.listLeadDisqualificationReasons$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<CommercialReasonDto>>): Array<CommercialReasonDto> => r.body)
    );
  }

  /** Path part for operation `createLeadDisqualificationReason()` */
  static readonly CreateLeadDisqualificationReasonPath = '/api/v1/lead-disqualification-reasons';

  /**
   * Create lead disqualification reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createLeadDisqualificationReason()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createLeadDisqualificationReason$Response(params: CreateLeadDisqualificationReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = createLeadDisqualificationReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create lead disqualification reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createLeadDisqualificationReason$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createLeadDisqualificationReason(params: CreateLeadDisqualificationReason$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.createLeadDisqualificationReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `getLeadDisqualificationReasonById()` */
  static readonly GetLeadDisqualificationReasonByIdPath = '/api/v1/lead-disqualification-reasons/{id}';

  /**
   * Get lead disqualification reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getLeadDisqualificationReasonById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getLeadDisqualificationReasonById$Response(params: GetLeadDisqualificationReasonById$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = getLeadDisqualificationReasonById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get lead disqualification reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getLeadDisqualificationReasonById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getLeadDisqualificationReasonById(params: GetLeadDisqualificationReasonById$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.getLeadDisqualificationReasonById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `updateLeadDisqualificationReason()` */
  static readonly UpdateLeadDisqualificationReasonPath = '/api/v1/lead-disqualification-reasons/{id}';

  /**
   * Update lead disqualification reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateLeadDisqualificationReason()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateLeadDisqualificationReason$Response(params: UpdateLeadDisqualificationReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = updateLeadDisqualificationReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update lead disqualification reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateLeadDisqualificationReason$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateLeadDisqualificationReason(params: UpdateLeadDisqualificationReason$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.updateLeadDisqualificationReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `deleteLeadDisqualificationReason()` */
  static readonly DeleteLeadDisqualificationReasonPath = '/api/v1/lead-disqualification-reasons/{id}';

  /**
   * Delete lead disqualification reason.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted lead still points at the row in the database.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteLeadDisqualificationReason()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteLeadDisqualificationReason$Response(params: DeleteLeadDisqualificationReason$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteLeadDisqualificationReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete lead disqualification reason.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted lead still points at the row in the database.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteLeadDisqualificationReason$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteLeadDisqualificationReason(params: DeleteLeadDisqualificationReason$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteLeadDisqualificationReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `deactivateLeadDisqualificationReason()` */
  static readonly DeactivateLeadDisqualificationReasonPath = '/api/v1/lead-disqualification-reasons/{id}/deactivate';

  /**
   * Deactivate lead disqualification reason.
   *
   * Stops offering the reason on new closures. Records already pointing at it keep pointing: a reason that explains last year's losses is never deleted.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateLeadDisqualificationReason()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateLeadDisqualificationReason$Response(params: DeactivateLeadDisqualificationReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = deactivateLeadDisqualificationReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate lead disqualification reason.
   *
   * Stops offering the reason on new closures. Records already pointing at it keep pointing: a reason that explains last year's losses is never deleted.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateLeadDisqualificationReason$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateLeadDisqualificationReason(params: DeactivateLeadDisqualificationReason$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.deactivateLeadDisqualificationReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

  /** Path part for operation `activateLeadDisqualificationReason()` */
  static readonly ActivateLeadDisqualificationReasonPath = '/api/v1/lead-disqualification-reasons/{id}/activate';

  /**
   * Reactivate lead disqualification reason.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `activateLeadDisqualificationReason()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateLeadDisqualificationReason$Response(params: ActivateLeadDisqualificationReason$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialReasonDto>> {
    const obs = activateLeadDisqualificationReason(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reactivate lead disqualification reason.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `activateLeadDisqualificationReason$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateLeadDisqualificationReason(params: ActivateLeadDisqualificationReason$Params, context?: HttpContext): Observable<CommercialReasonDto> {
    const resp = this.activateLeadDisqualificationReason$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialReasonDto>): CommercialReasonDto => r.body)
    );
  }

}
