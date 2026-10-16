/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { AttachmentPolicy } from '../models/attachment-policy';
import { getAttachmentPolicy } from '../fn/attachments/get-attachment-policy';
import { GetAttachmentPolicy$Params } from '../fn/attachments/get-attachment-policy';

@Injectable({ providedIn: 'root' })
export class AttachmentsApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `getAttachmentPolicy()` */
  static readonly GetAttachmentPolicyPath = '/api/v1/attachments/policy';

  /**
   * What the server accepts as an attachment.
   *
   * Size limit and allowed extensions/content types, so the screen can filter before uploading and warn before trying. Publishing the allowlist loosens nothing: the server still checks extension, declared type and content signature, and all three must agree.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getAttachmentPolicy()` instead.
   *
   * This method doesn't expect any request body.
   */
  getAttachmentPolicy$Response(params?: GetAttachmentPolicy$Params, context?: HttpContext): Observable<StrictHttpResponse<AttachmentPolicy>> {
    const obs = getAttachmentPolicy(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * What the server accepts as an attachment.
   *
   * Size limit and allowed extensions/content types, so the screen can filter before uploading and warn before trying. Publishing the allowlist loosens nothing: the server still checks extension, declared type and content signature, and all three must agree.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getAttachmentPolicy$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getAttachmentPolicy(params?: GetAttachmentPolicy$Params, context?: HttpContext): Observable<AttachmentPolicy> {
    const resp = this.getAttachmentPolicy$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AttachmentPolicy>): AttachmentPolicy => r.body)
    );
  }

}
