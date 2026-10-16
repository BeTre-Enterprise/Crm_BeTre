/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { getUserAccess } from '../fn/users/get-user-access';
import { GetUserAccess$Params } from '../fn/users/get-user-access';
import { UserAccessDto } from '../models/user-access-dto';

@Injectable({ providedIn: 'root' })
export class UsersApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `getUserAccess()` */
  static readonly GetUserAccessPath = '/api/v1/users/{id}/access';

  /**
   * Get effective capabilities of a user.
   *
   * The capabilities the user's roles grant, with the ownership scope of each. Derived from the permission matrix on the server so the UI never reimplements it.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getUserAccess()` instead.
   *
   * This method doesn't expect any request body.
   */
  getUserAccess$Response(params: GetUserAccess$Params, context?: HttpContext): Observable<StrictHttpResponse<UserAccessDto>> {
    const obs = getUserAccess(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get effective capabilities of a user.
   *
   * The capabilities the user's roles grant, with the ownership scope of each. Derived from the permission matrix on the server so the UI never reimplements it.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getUserAccess$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getUserAccess(params: GetUserAccess$Params, context?: HttpContext): Observable<UserAccessDto> {
    const resp = this.getUserAccess$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<UserAccessDto>): UserAccessDto => r.body)
    );
  }

}
