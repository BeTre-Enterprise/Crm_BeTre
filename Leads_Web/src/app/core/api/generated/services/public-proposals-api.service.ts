/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { acceptPublicProposal } from '../fn/public-proposals/accept-public-proposal';
import { AcceptPublicProposal$Params } from '../fn/public-proposals/accept-public-proposal';
import { PublicProposalDecisionResultDto } from '../models/public-proposal-decision-result-dto';
import { PublicProposalDto } from '../models/public-proposal-dto';
import { rejectPublicProposal } from '../fn/public-proposals/reject-public-proposal';
import { RejectPublicProposal$Params } from '../fn/public-proposals/reject-public-proposal';
import { viewPublicProposal } from '../fn/public-proposals/view-public-proposal';
import { ViewPublicProposal$Params } from '../fn/public-proposals/view-public-proposal';
import { viewPublicProposalDocument } from '../fn/public-proposals/view-public-proposal-document';
import { ViewPublicProposalDocument$Params } from '../fn/public-proposals/view-public-proposal-document';

@Injectable({ providedIn: 'root' })
export class PublicProposalsApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `viewPublicProposal()` */
  static readonly ViewPublicProposalPath = '/api/v1/public/proposals/{token}';

  /**
   * The proposal, as the person holding the link sees it.
   *
   * Anonymous and rate limited. The only guard is the token being unguessable, so the surface is narrow: no listing, no internal ids in the response, and **the same answer for every reason to refuse** — invalid token, expired, revoked, draft and non-existent proposal are indistinguishable from outside. Telling them apart would tell whoever is trying which guess got closer.
   *
   * The payload is built field by field: cost, markup, owner and CRM ids do not cross. A commercial document does not show the sender's margin.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `viewPublicProposal()` instead.
   *
   * This method doesn't expect any request body.
   */
  viewPublicProposal$Response(params: ViewPublicProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<PublicProposalDto>> {
    const obs = viewPublicProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The proposal, as the person holding the link sees it.
   *
   * Anonymous and rate limited. The only guard is the token being unguessable, so the surface is narrow: no listing, no internal ids in the response, and **the same answer for every reason to refuse** — invalid token, expired, revoked, draft and non-existent proposal are indistinguishable from outside. Telling them apart would tell whoever is trying which guess got closer.
   *
   * The payload is built field by field: cost, markup, owner and CRM ids do not cross. A commercial document does not show the sender's margin.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `viewPublicProposal$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  viewPublicProposal(params: ViewPublicProposal$Params, context?: HttpContext): Observable<PublicProposalDto> {
    const resp = this.viewPublicProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PublicProposalDto>): PublicProposalDto => r.body)
    );
  }

  /** Path part for operation `viewPublicProposalDocument()` */
  static readonly ViewPublicProposalDocumentPath = '/api/v1/public/proposals/{token}/document.html';

  /**
   * The same document as printable HTML.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `viewPublicProposalDocument()` instead.
   *
   * This method doesn't expect any request body.
   */
  viewPublicProposalDocument$Response(params: ViewPublicProposalDocument$Params, context?: HttpContext): Observable<StrictHttpResponse<string>> {
    const obs = viewPublicProposalDocument(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The same document as printable HTML.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `viewPublicProposalDocument$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  viewPublicProposalDocument(params: ViewPublicProposalDocument$Params, context?: HttpContext): Observable<string> {
    const resp = this.viewPublicProposalDocument$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<string>): string => r.body)
    );
  }

  /** Path part for operation `acceptPublicProposal()` */
  static readonly AcceptPublicProposalPath = '/api/v1/public/proposals/{token}/accept';

  /**
   * The client accepts the version they are reading.
   *
   * Repeating returns the first decision without reprocessing anything: a double click and the still-open tab coming back are the normal path, and answering with an error right then frightens whoever just approved. On acceptance the commercial agreement (#66) is created idempotently.
   *
   * Identification is **declared, not verified** — this is not an electronic signature. The name and e-mail serve the next commercial conversation; the legal document, when it exists, is attached to the agreement.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `acceptPublicProposal()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  acceptPublicProposal$Response(params: AcceptPublicProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<PublicProposalDecisionResultDto>> {
    const obs = acceptPublicProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The client accepts the version they are reading.
   *
   * Repeating returns the first decision without reprocessing anything: a double click and the still-open tab coming back are the normal path, and answering with an error right then frightens whoever just approved. On acceptance the commercial agreement (#66) is created idempotently.
   *
   * Identification is **declared, not verified** — this is not an electronic signature. The name and e-mail serve the next commercial conversation; the legal document, when it exists, is attached to the agreement.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `acceptPublicProposal$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  acceptPublicProposal(params: AcceptPublicProposal$Params, context?: HttpContext): Observable<PublicProposalDecisionResultDto> {
    const resp = this.acceptPublicProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PublicProposalDecisionResultDto>): PublicProposalDecisionResultDto => r.body)
    );
  }

  /** Path part for operation `rejectPublicProposal()` */
  static readonly RejectPublicProposalPath = '/api/v1/public/proposals/{token}/reject';

  /**
   * The client declines the version they are reading.
   *
   * The reason is required — a refusal without one leaves the next conversation blind.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `rejectPublicProposal()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  rejectPublicProposal$Response(params: RejectPublicProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<PublicProposalDecisionResultDto>> {
    const obs = rejectPublicProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The client declines the version they are reading.
   *
   * The reason is required — a refusal without one leaves the next conversation blind.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `rejectPublicProposal$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  rejectPublicProposal(params: RejectPublicProposal$Params, context?: HttpContext): Observable<PublicProposalDecisionResultDto> {
    const resp = this.rejectPublicProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PublicProposalDecisionResultDto>): PublicProposalDecisionResultDto => r.body)
    );
  }

}
