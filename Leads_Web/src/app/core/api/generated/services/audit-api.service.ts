/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { AuditLogDto } from '../models/audit-log-dto';
import { getAuditLogById } from '../fn/audit/get-audit-log-by-id';
import { GetAuditLogById$Params } from '../fn/audit/get-audit-log-by-id';
import { PagedAuditLogs } from '../models/paged-audit-logs';
import { searchAuditLogs } from '../fn/audit/search-audit-logs';
import { SearchAuditLogs$Params } from '../fn/audit/search-audit-logs';

@Injectable({ providedIn: 'root' })
export class AuditApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `searchAuditLogs()` */
  static readonly SearchAuditLogsPath = '/api/v1/audit-logs';

  /**
   * Search audit logs.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `searchAuditLogs()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchAuditLogs$Response(params?: SearchAuditLogs$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedAuditLogs>> {
    const obs = searchAuditLogs(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search audit logs.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `searchAuditLogs$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchAuditLogs(params?: SearchAuditLogs$Params, context?: HttpContext): Observable<PagedAuditLogs> {
    const resp = this.searchAuditLogs$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedAuditLogs>): PagedAuditLogs => r.body)
    );
  }

  /** Path part for operation `getAuditLogById()` */
  static readonly GetAuditLogByIdPath = '/api/v1/audit-logs/{id}';

  /**
   * Get audit log by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getAuditLogById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getAuditLogById$Response(params: GetAuditLogById$Params, context?: HttpContext): Observable<StrictHttpResponse<AuditLogDto>> {
    const obs = getAuditLogById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get audit log by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getAuditLogById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getAuditLogById(params: GetAuditLogById$Params, context?: HttpContext): Observable<AuditLogDto> {
    const resp = this.getAuditLogById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AuditLogDto>): AuditLogDto => r.body)
    );
  }

}
