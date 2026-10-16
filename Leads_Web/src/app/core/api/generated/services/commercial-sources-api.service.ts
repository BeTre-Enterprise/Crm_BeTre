/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { activateCommercialSource } from '../fn/commercial-sources/activate-commercial-source';
import { ActivateCommercialSource$Params } from '../fn/commercial-sources/activate-commercial-source';
import { CommercialSourceDto } from '../models/commercial-source-dto';
import { createCommercialSource } from '../fn/commercial-sources/create-commercial-source';
import { CreateCommercialSource$Params } from '../fn/commercial-sources/create-commercial-source';
import { deactivateCommercialSource } from '../fn/commercial-sources/deactivate-commercial-source';
import { DeactivateCommercialSource$Params } from '../fn/commercial-sources/deactivate-commercial-source';
import { deleteCommercialSource } from '../fn/commercial-sources/delete-commercial-source';
import { DeleteCommercialSource$Params } from '../fn/commercial-sources/delete-commercial-source';
import { getCommercialSourceById } from '../fn/commercial-sources/get-commercial-source-by-id';
import { GetCommercialSourceById$Params } from '../fn/commercial-sources/get-commercial-source-by-id';
import { listCommercialSources } from '../fn/commercial-sources/list-commercial-sources';
import { ListCommercialSources$Params } from '../fn/commercial-sources/list-commercial-sources';
import { updateCommercialSource } from '../fn/commercial-sources/update-commercial-source';
import { UpdateCommercialSource$Params } from '../fn/commercial-sources/update-commercial-source';

@Injectable({ providedIn: 'root' })
export class CommercialSourcesApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listCommercialSources()` */
  static readonly ListCommercialSourcesPath = '/api/v1/commercial-sources';

  /**
   * List commercial sources.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listCommercialSources()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommercialSources$Response(params?: ListCommercialSources$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommercialSourceDto>>> {
    const obs = listCommercialSources(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List commercial sources.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listCommercialSources$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommercialSources(params?: ListCommercialSources$Params, context?: HttpContext): Observable<Array<CommercialSourceDto>> {
    const resp = this.listCommercialSources$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<CommercialSourceDto>>): Array<CommercialSourceDto> => r.body)
    );
  }

  /** Path part for operation `createCommercialSource()` */
  static readonly CreateCommercialSourcePath = '/api/v1/commercial-sources';

  /**
   * Create commercial source.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createCommercialSource()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createCommercialSource$Response(params: CreateCommercialSource$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialSourceDto>> {
    const obs = createCommercialSource(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create commercial source.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createCommercialSource$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createCommercialSource(params: CreateCommercialSource$Params, context?: HttpContext): Observable<CommercialSourceDto> {
    const resp = this.createCommercialSource$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialSourceDto>): CommercialSourceDto => r.body)
    );
  }

  /** Path part for operation `getCommercialSourceById()` */
  static readonly GetCommercialSourceByIdPath = '/api/v1/commercial-sources/{id}';

  /**
   * Get commercial source.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCommercialSourceById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommercialSourceById$Response(params: GetCommercialSourceById$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialSourceDto>> {
    const obs = getCommercialSourceById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get commercial source.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCommercialSourceById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommercialSourceById(params: GetCommercialSourceById$Params, context?: HttpContext): Observable<CommercialSourceDto> {
    const resp = this.getCommercialSourceById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialSourceDto>): CommercialSourceDto => r.body)
    );
  }

  /** Path part for operation `updateCommercialSource()` */
  static readonly UpdateCommercialSourcePath = '/api/v1/commercial-sources/{id}';

  /**
   * Update commercial source.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateCommercialSource()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateCommercialSource$Response(params: UpdateCommercialSource$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialSourceDto>> {
    const obs = updateCommercialSource(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update commercial source.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateCommercialSource$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateCommercialSource(params: UpdateCommercialSource$Params, context?: HttpContext): Observable<CommercialSourceDto> {
    const resp = this.updateCommercialSource$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialSourceDto>): CommercialSourceDto => r.body)
    );
  }

  /** Path part for operation `deleteCommercialSource()` */
  static readonly DeleteCommercialSourcePath = '/api/v1/commercial-sources/{id}';

  /**
   * Delete commercial source.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted lead still points at the row in the database.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteCommercialSource()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteCommercialSource$Response(params: DeleteCommercialSource$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteCommercialSource(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete commercial source.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted lead still points at the row in the database.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteCommercialSource$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteCommercialSource(params: DeleteCommercialSource$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteCommercialSource$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `deactivateCommercialSource()` */
  static readonly DeactivateCommercialSourcePath = '/api/v1/commercial-sources/{id}/deactivate';

  /**
   * Deactivate commercial source.
   *
   * Stops offering the source on new records. History keeps pointing at it: a source that explains where last year's pipeline came from is never deleted.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateCommercialSource()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateCommercialSource$Response(params: DeactivateCommercialSource$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialSourceDto>> {
    const obs = deactivateCommercialSource(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate commercial source.
   *
   * Stops offering the source on new records. History keeps pointing at it: a source that explains where last year's pipeline came from is never deleted.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateCommercialSource$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateCommercialSource(params: DeactivateCommercialSource$Params, context?: HttpContext): Observable<CommercialSourceDto> {
    const resp = this.deactivateCommercialSource$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialSourceDto>): CommercialSourceDto => r.body)
    );
  }

  /** Path part for operation `activateCommercialSource()` */
  static readonly ActivateCommercialSourcePath = '/api/v1/commercial-sources/{id}/activate';

  /**
   * Reactivate commercial source.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `activateCommercialSource()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateCommercialSource$Response(params: ActivateCommercialSource$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialSourceDto>> {
    const obs = activateCommercialSource(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reactivate commercial source.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `activateCommercialSource$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateCommercialSource(params: ActivateCommercialSource$Params, context?: HttpContext): Observable<CommercialSourceDto> {
    const resp = this.activateCommercialSource$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialSourceDto>): CommercialSourceDto => r.body)
    );
  }

}
