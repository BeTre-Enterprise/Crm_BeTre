/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { ContactOverview } from '../models/contact-overview';
import { DuplicateCandidatesResponse } from '../models/duplicate-candidates-response';
import { getContactOverview } from '../fn/contacts/get-contact-overview';
import { GetContactOverview$Params } from '../fn/contacts/get-contact-overview';
import { MergePreviewResult } from '../models/merge-preview-result';
import { preflightContactDuplicates } from '../fn/contacts/preflight-contact-duplicates';
import { PreflightContactDuplicates$Params } from '../fn/contacts/preflight-contact-duplicates';
import { previewContactMerge } from '../fn/contacts/preview-contact-merge';
import { PreviewContactMerge$Params } from '../fn/contacts/preview-contact-merge';

@Injectable({ providedIn: 'root' })
export class ContactsApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `preflightContactDuplicates()` */
  static readonly PreflightContactDuplicatesPath = '/api/v1/contacts/duplicates/preflight';

  /**
   * Check for duplicates before the record exists.
   *
   * An e-mail already used inside the same company blocks because a unique index backs it: warning and letting it through would only postpone the error to the INSERT.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `preflightContactDuplicates()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  preflightContactDuplicates$Response(params: PreflightContactDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
    const obs = preflightContactDuplicates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Check for duplicates before the record exists.
   *
   * An e-mail already used inside the same company blocks because a unique index backs it: warning and letting it through would only postpone the error to the INSERT.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `preflightContactDuplicates$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  preflightContactDuplicates(params: PreflightContactDuplicates$Params, context?: HttpContext): Observable<DuplicateCandidatesResponse> {
    const resp = this.preflightContactDuplicates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<DuplicateCandidatesResponse>): DuplicateCandidatesResponse => r.body)
    );
  }

  /** Path part for operation `getContactOverview()` */
  static readonly GetContactOverviewPath = '/api/v1/contacts/{id}/overview';

  /**
   * The person, the link and the work around them.
   *
   * Professional summary, channels, the company (only what is needed to recognise and open it — this does not repeat the Company 360), owner, the deals the contact takes part in, upcoming activities and the leads that originated them.
   * A contact takes part in a deal in two ways: as the opportunity's primary contact, or because someone logged an activity of theirs on it. Both count — looking only at `primaryContactId` concludes that the project's technical contact never took part in anything.
   * The timeline is not embedded; it is paginated and has its own endpoint.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getContactOverview()` instead.
   *
   * This method doesn't expect any request body.
   */
  getContactOverview$Response(params: GetContactOverview$Params, context?: HttpContext): Observable<StrictHttpResponse<ContactOverview>> {
    const obs = getContactOverview(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The person, the link and the work around them.
   *
   * Professional summary, channels, the company (only what is needed to recognise and open it — this does not repeat the Company 360), owner, the deals the contact takes part in, upcoming activities and the leads that originated them.
   * A contact takes part in a deal in two ways: as the opportunity's primary contact, or because someone logged an activity of theirs on it. Both count — looking only at `primaryContactId` concludes that the project's technical contact never took part in anything.
   * The timeline is not embedded; it is paginated and has its own endpoint.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getContactOverview$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getContactOverview(params: GetContactOverview$Params, context?: HttpContext): Observable<ContactOverview> {
    const resp = this.getContactOverview$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ContactOverview>): ContactOverview => r.body)
    );
  }

  /** Path part for operation `previewContactMerge()` */
  static readonly PreviewContactMergePath = '/api/v1/contacts/{winnerId}/merge/preview';

  /**
   * Impact of the merge, before executing it.
   *
   * Pure read, and it takes the same capability as the merge: whoever cannot unify does not need a side-by-side portrait of two records.
   * A merge is logically destructive — the loser leaves circulation and the relationships change owner — and there is no undo. Confirming without seeing the impact is confirming in the dark. The response carries a previewToken; sending it back on the merge turns a confirmation over changed state into a conflict instead of a silent execution.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `previewContactMerge()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  previewContactMerge$Response(params: PreviewContactMerge$Params, context?: HttpContext): Observable<StrictHttpResponse<MergePreviewResult>> {
    const obs = previewContactMerge(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Impact of the merge, before executing it.
   *
   * Pure read, and it takes the same capability as the merge: whoever cannot unify does not need a side-by-side portrait of two records.
   * A merge is logically destructive — the loser leaves circulation and the relationships change owner — and there is no undo. Confirming without seeing the impact is confirming in the dark. The response carries a previewToken; sending it back on the merge turns a confirmation over changed state into a conflict instead of a silent execution.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `previewContactMerge$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  previewContactMerge(params: PreviewContactMerge$Params, context?: HttpContext): Observable<MergePreviewResult> {
    const resp = this.previewContactMerge$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<MergePreviewResult>): MergePreviewResult => r.body)
    );
  }

}
