/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { acceptProposal } from '../fn/proposals/accept-proposal';
import { AcceptProposal$Params } from '../fn/proposals/accept-proposal';
import { attachCommercialAgreementLegalDocument } from '../fn/proposals/attach-commercial-agreement-legal-document';
import { AttachCommercialAgreementLegalDocument$Params } from '../fn/proposals/attach-commercial-agreement-legal-document';
import { cancelProposal } from '../fn/proposals/cancel-proposal';
import { CancelProposal$Params } from '../fn/proposals/cancel-proposal';
import { CommercialAgreementDto } from '../models/commercial-agreement-dto';
import { createProposal } from '../fn/proposals/create-proposal';
import { CreateProposal$Params } from '../fn/proposals/create-proposal';
import { createProposalFromEstimate } from '../fn/proposals/create-proposal-from-estimate';
import { CreateProposalFromEstimate$Params } from '../fn/proposals/create-proposal-from-estimate';
import { createProposalRevision } from '../fn/proposals/create-proposal-revision';
import { CreateProposalRevision$Params } from '../fn/proposals/create-proposal-revision';
import { createProposalShareLink } from '../fn/proposals/create-proposal-share-link';
import { CreateProposalShareLink$Params } from '../fn/proposals/create-proposal-share-link';
import { deleteProposal } from '../fn/proposals/delete-proposal';
import { DeleteProposal$Params } from '../fn/proposals/delete-proposal';
import { getCommercialAgreement } from '../fn/proposals/get-commercial-agreement';
import { GetCommercialAgreement$Params } from '../fn/proposals/get-commercial-agreement';
import { getCommercialAgreementByOpportunity } from '../fn/proposals/get-commercial-agreement-by-opportunity';
import { GetCommercialAgreementByOpportunity$Params } from '../fn/proposals/get-commercial-agreement-by-opportunity';
import { getProposalById } from '../fn/proposals/get-proposal-by-id';
import { GetProposalById$Params } from '../fn/proposals/get-proposal-by-id';
import { getProposalDocumentHtml } from '../fn/proposals/get-proposal-document-html';
import { GetProposalDocumentHtml$Params } from '../fn/proposals/get-proposal-document-html';
import { getProposalDocumentPdf } from '../fn/proposals/get-proposal-document-pdf';
import { GetProposalDocumentPdf$Params } from '../fn/proposals/get-proposal-document-pdf';
import { getProposalShareLink } from '../fn/proposals/get-proposal-share-link';
import { GetProposalShareLink$Params } from '../fn/proposals/get-proposal-share-link';
import { getProposalVersions } from '../fn/proposals/get-proposal-versions';
import { GetProposalVersions$Params } from '../fn/proposals/get-proposal-versions';
import { PagedProposals } from '../models/paged-proposals';
import { ProposalDetailsDto } from '../models/proposal-details-dto';
import { ProposalShareLinkCreatedDto } from '../models/proposal-share-link-created-dto';
import { ProposalShareLinkStatusDto } from '../models/proposal-share-link-status-dto';
import { ProposalVersionSummaryDto } from '../models/proposal-version-summary-dto';
import { rejectProposal } from '../fn/proposals/reject-proposal';
import { RejectProposal$Params } from '../fn/proposals/reject-proposal';
import { restoreProposal } from '../fn/proposals/restore-proposal';
import { RestoreProposal$Params } from '../fn/proposals/restore-proposal';
import { revokeProposalShareLink } from '../fn/proposals/revoke-proposal-share-link';
import { RevokeProposalShareLink$Params } from '../fn/proposals/revoke-proposal-share-link';
import { searchProposals } from '../fn/proposals/search-proposals';
import { SearchProposals$Params } from '../fn/proposals/search-proposals';
import { sendProposal } from '../fn/proposals/send-proposal';
import { SendProposal$Params } from '../fn/proposals/send-proposal';
import { updateProposal } from '../fn/proposals/update-proposal';
import { UpdateProposal$Params } from '../fn/proposals/update-proposal';

@Injectable({ providedIn: 'root' })
export class ProposalsApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `searchProposals()` */
  static readonly SearchProposalsPath = '/api/v1/proposals';

  /**
   * Search proposals.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `searchProposals()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchProposals$Response(params?: SearchProposals$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedProposals>> {
    const obs = searchProposals(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search proposals.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `searchProposals$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchProposals(params?: SearchProposals$Params, context?: HttpContext): Observable<PagedProposals> {
    const resp = this.searchProposals$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedProposals>): PagedProposals => r.body)
    );
  }

  /** Path part for operation `getProposalById()` */
  static readonly GetProposalByIdPath = '/api/v1/proposals/{id}';

  /**
   * Get proposal by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getProposalById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalById$Response(params: GetProposalById$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = getProposalById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get proposal by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getProposalById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalById(params: GetProposalById$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.getProposalById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `updateProposal()` */
  static readonly UpdateProposalPath = '/api/v1/proposals/{id}';

  /**
   * Update draft proposal.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateProposal()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateProposal$Response(params: UpdateProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = updateProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update draft proposal.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateProposal$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateProposal(params: UpdateProposal$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.updateProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `deleteProposal()` */
  static readonly DeleteProposalPath = '/api/v1/proposals/{id}';

  /**
   * Take the proposal out of the lists; with permanent=true, out of the table.
   *
   * One door, with the destructive variant made explicit. The normal path preserves everything — the row, the archived documents, the timeline and the audit trail — and comes back through `restore`. It works in every state, because tidying a list is not a commercial decision.
   *
   * `permanent=true` only passes for the draft that never took part in anything: never sent, no archived document, and no later version born from it. When it does not pass, the answer is `409` with **the list of reasons** — "cannot" without "why" makes whoever is operating try again sideways.
   *
   * A reason is required either way, and it is recorded in the audit log.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteProposal()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteProposal$Response(params: DeleteProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = deleteProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Take the proposal out of the lists; with permanent=true, out of the table.
   *
   * One door, with the destructive variant made explicit. The normal path preserves everything — the row, the archived documents, the timeline and the audit trail — and comes back through `restore`. It works in every state, because tidying a list is not a commercial decision.
   *
   * `permanent=true` only passes for the draft that never took part in anything: never sent, no archived document, and no later version born from it. When it does not pass, the answer is `409` with **the list of reasons** — "cannot" without "why" makes whoever is operating try again sideways.
   *
   * A reason is required either way, and it is recorded in the audit log.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteProposal$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteProposal(params: DeleteProposal$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.deleteProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `getProposalDocumentHtml()` */
  static readonly GetProposalDocumentHtmlPath = '/api/v1/proposals/{id}/document.html';

  /**
   * Download proposal document as HTML.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getProposalDocumentHtml()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalDocumentHtml$Response(params: GetProposalDocumentHtml$Params, context?: HttpContext): Observable<StrictHttpResponse<string>> {
    const obs = getProposalDocumentHtml(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Download proposal document as HTML.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getProposalDocumentHtml$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalDocumentHtml(params: GetProposalDocumentHtml$Params, context?: HttpContext): Observable<string> {
    const resp = this.getProposalDocumentHtml$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<string>): string => r.body)
    );
  }

  /** Path part for operation `getProposalDocumentPdf()` */
  static readonly GetProposalDocumentPdfPath = '/api/v1/proposals/{id}/document.pdf';

  /**
   * Download and archive proposal document as PDF.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getProposalDocumentPdf()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalDocumentPdf$Response(params: GetProposalDocumentPdf$Params, context?: HttpContext): Observable<StrictHttpResponse<Blob>> {
    const obs = getProposalDocumentPdf(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Download and archive proposal document as PDF.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getProposalDocumentPdf$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalDocumentPdf(params: GetProposalDocumentPdf$Params, context?: HttpContext): Observable<Blob> {
    const resp = this.getProposalDocumentPdf$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Blob>): Blob => r.body)
    );
  }

  /** Path part for operation `createProposalFromEstimate()` */
  static readonly CreateProposalFromEstimatePath = '/api/v1/proposals/from-estimate';

  /**
   * Create proposal from estimate.
   *
   * Preserves commercial pricing fields from the source estimate.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createProposalFromEstimate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createProposalFromEstimate$Response(params: CreateProposalFromEstimate$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = createProposalFromEstimate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create proposal from estimate.
   *
   * Preserves commercial pricing fields from the source estimate.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createProposalFromEstimate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createProposalFromEstimate(params: CreateProposalFromEstimate$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.createProposalFromEstimate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `sendProposal()` */
  static readonly SendProposalPath = '/api/v1/proposals/{id}/send';

  /**
   * Send proposal.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `sendProposal()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  sendProposal$Response(params: SendProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = sendProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Send proposal.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `sendProposal$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  sendProposal(params: SendProposal$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.sendProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `createProposalRevision()` */
  static readonly CreateProposalRevisionPath = '/api/v1/proposals/{id}/revisions';

  /**
   * Open the next version from one already presented to the client.
   *
   * Replaces `return-to-draft`, which reopened the **sent** proposal itself and let its content be replaced. After that the document that left the company and the record left in the database were different things, and the difference was invisible: there was no way to answer "what was in the proposal the client rejected".
   *
   * Negotiating creates a new version pointing at the previous one, which stays intact with the status it reached. That is what makes v1 immutable in fact, and not by the discipline of whoever is operating. Answers `201` with the **new** version.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createProposalRevision()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createProposalRevision$Response(params: CreateProposalRevision$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = createProposalRevision(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Open the next version from one already presented to the client.
   *
   * Replaces `return-to-draft`, which reopened the **sent** proposal itself and let its content be replaced. After that the document that left the company and the record left in the database were different things, and the difference was invisible: there was no way to answer "what was in the proposal the client rejected".
   *
   * Negotiating creates a new version pointing at the previous one, which stays intact with the status it reached. That is what makes v1 immutable in fact, and not by the discipline of whoever is operating. Answers `201` with the **new** version.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createProposalRevision$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createProposalRevision(params: CreateProposalRevision$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.createProposalRevision$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `cancelProposal()` */
  static readonly CancelProposalPath = '/api/v1/proposals/{id}/cancel';

  /**
   * Withdraw the proposal before the client decides.
   *
   * Not a rejection. Giving up on a sent proposal had only two paths and both lied: recording it as rejected, which puts a decision the client never took into the loss report, or leaving it open forever waiting for an answer nobody expects.
   *
   * Requires `proposals.decide`, not the administrative capability: whoever withdraws is whoever ran the negotiation. A proposal already accepted or rejected cannot be cancelled — that would overwrite the only record of what the client answered.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `cancelProposal()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  cancelProposal$Response(params: CancelProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = cancelProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Withdraw the proposal before the client decides.
   *
   * Not a rejection. Giving up on a sent proposal had only two paths and both lied: recording it as rejected, which puts a decision the client never took into the loss report, or leaving it open forever waiting for an answer nobody expects.
   *
   * Requires `proposals.decide`, not the administrative capability: whoever withdraws is whoever ran the negotiation. A proposal already accepted or rejected cannot be cancelled — that would overwrite the only record of what the client answered.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `cancelProposal$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  cancelProposal(params: CancelProposal$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.cancelProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `createProposal()` */
  static readonly CreateProposalPath = '/api/v1/opportunities/{opportunityId}/proposals';

  /**
   * Create proposal for opportunity.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createProposal()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createProposal$Response(params: CreateProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = createProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create proposal for opportunity.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createProposal$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createProposal(params: CreateProposal$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.createProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `restoreProposal()` */
  static readonly RestoreProposalPath = '/api/v1/proposals/{id}/restore';

  /**
   * Put the proposal back into the lists.
   *
   * Removing without a way back is deleting under another name — and whoever removed the wrong proposal finds that out afterwards. The removal reason goes with it: it described an exit that no longer holds.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `restoreProposal()` instead.
   *
   * This method doesn't expect any request body.
   */
  restoreProposal$Response(params: RestoreProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = restoreProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Put the proposal back into the lists.
   *
   * Removing without a way back is deleting under another name — and whoever removed the wrong proposal finds that out afterwards. The removal reason goes with it: it described an exit that no longer holds.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `restoreProposal$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  restoreProposal(params: RestoreProposal$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.restoreProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `getCommercialAgreement()` */
  static readonly GetCommercialAgreementPath = '/api/v1/commercial-agreements/{id}';

  /**
   * The accepted commercial condition, frozen at acceptance.
   *
   * Marking the proposal accepted and the opportunity won does not answer "what exactly was closed": the opportunity stays editable, the catalog changes name and price, and the proposal can leave the lists. Six months later, reconstituting the deal meant opening the archived PDF and reading it.
   *
   * Nothing here is recalculated and there is no update path. Names, values and terms were copied once, at acceptance, and keep saying the same thing. Commercial metrics may read from it; invoices do not come from it.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCommercialAgreement()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommercialAgreement$Response(params: GetCommercialAgreement$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialAgreementDto>> {
    const obs = getCommercialAgreement(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The accepted commercial condition, frozen at acceptance.
   *
   * Marking the proposal accepted and the opportunity won does not answer "what exactly was closed": the opportunity stays editable, the catalog changes name and price, and the proposal can leave the lists. Six months later, reconstituting the deal meant opening the archived PDF and reading it.
   *
   * Nothing here is recalculated and there is no update path. Names, values and terms were copied once, at acceptance, and keep saying the same thing. Commercial metrics may read from it; invoices do not come from it.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCommercialAgreement$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommercialAgreement(params: GetCommercialAgreement$Params, context?: HttpContext): Observable<CommercialAgreementDto> {
    const resp = this.getCommercialAgreement$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialAgreementDto>): CommercialAgreementDto => r.body)
    );
  }

  /** Path part for operation `attachCommercialAgreementLegalDocument()` */
  static readonly AttachCommercialAgreementLegalDocumentPath = '/api/v1/commercial-agreements/{id}/legal-document';

  /**
   * Point the agreement at the signed contract.
   *
   * Does not change any term: attaching the signed PDF records that it exists, it does not renegotiate what was agreed. Replacing a contract already attached is refused — that would be exactly the silent edit this record exists to prevent.
   *
   * The attachment must already belong to this deal's opportunity or proposal; otherwise the attachment id coming from the client would let an agreement point at another deal's document.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `attachCommercialAgreementLegalDocument()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  attachCommercialAgreementLegalDocument$Response(params: AttachCommercialAgreementLegalDocument$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialAgreementDto>> {
    const obs = attachCommercialAgreementLegalDocument(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Point the agreement at the signed contract.
   *
   * Does not change any term: attaching the signed PDF records that it exists, it does not renegotiate what was agreed. Replacing a contract already attached is refused — that would be exactly the silent edit this record exists to prevent.
   *
   * The attachment must already belong to this deal's opportunity or proposal; otherwise the attachment id coming from the client would let an agreement point at another deal's document.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `attachCommercialAgreementLegalDocument$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  attachCommercialAgreementLegalDocument(params: AttachCommercialAgreementLegalDocument$Params, context?: HttpContext): Observable<CommercialAgreementDto> {
    const resp = this.attachCommercialAgreementLegalDocument$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialAgreementDto>): CommercialAgreementDto => r.body)
    );
  }

  /** Path part for operation `getCommercialAgreementByOpportunity()` */
  static readonly GetCommercialAgreementByOpportunityPath = '/api/v1/opportunities/{opportunityId}/commercial-agreement';

  /**
   * The deal's agreement, if it has been closed.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCommercialAgreementByOpportunity()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommercialAgreementByOpportunity$Response(params: GetCommercialAgreementByOpportunity$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialAgreementDto>> {
    const obs = getCommercialAgreementByOpportunity(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The deal's agreement, if it has been closed.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCommercialAgreementByOpportunity$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommercialAgreementByOpportunity(params: GetCommercialAgreementByOpportunity$Params, context?: HttpContext): Observable<CommercialAgreementDto> {
    const resp = this.getCommercialAgreementByOpportunity$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommercialAgreementDto>): CommercialAgreementDto => r.body)
    );
  }

  /** Path part for operation `getProposalShareLink()` */
  static readonly GetProposalShareLinkPath = '/api/v1/proposals/{id}/share-link';

  /**
   * Link state — open, viewed, decided. Without the token.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getProposalShareLink()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalShareLink$Response(params: GetProposalShareLink$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalShareLinkStatusDto>> {
    const obs = getProposalShareLink(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Link state — open, viewed, decided. Without the token.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getProposalShareLink$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalShareLink(params: GetProposalShareLink$Params, context?: HttpContext): Observable<ProposalShareLinkStatusDto> {
    const resp = this.getProposalShareLink$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalShareLinkStatusDto>): ProposalShareLinkStatusDto => r.body)
    );
  }

  /** Path part for operation `createProposalShareLink()` */
  static readonly CreateProposalShareLinkPath = '/api/v1/proposals/{id}/share-link';

  /**
   * Create the link the client uses to view and decide this version.
   *
   * The token appears **once**, in this response. After that it exists nowhere in the system: the table stores only its SHA-256 hash, and not even the audit log records it. Losing the address means generating another — and generating another closes the previous one, because two live addresses for the same version are two things to revoke when something goes wrong, and somebody will forget one.
   *
   * A draft cannot be shared: the document is still being assembled, and the client would read a version nobody decided to present.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createProposalShareLink()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createProposalShareLink$Response(params: CreateProposalShareLink$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalShareLinkCreatedDto>> {
    const obs = createProposalShareLink(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create the link the client uses to view and decide this version.
   *
   * The token appears **once**, in this response. After that it exists nowhere in the system: the table stores only its SHA-256 hash, and not even the audit log records it. Losing the address means generating another — and generating another closes the previous one, because two live addresses for the same version are two things to revoke when something goes wrong, and somebody will forget one.
   *
   * A draft cannot be shared: the document is still being assembled, and the client would read a version nobody decided to present.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createProposalShareLink$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createProposalShareLink(params: CreateProposalShareLink$Params, context?: HttpContext): Observable<ProposalShareLinkCreatedDto> {
    const resp = this.createProposalShareLink$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalShareLinkCreatedDto>): ProposalShareLinkCreatedDto => r.body)
    );
  }

  /** Path part for operation `revokeProposalShareLink()` */
  static readonly RevokeProposalShareLinkPath = '/api/v1/proposals/{id}/share-link';

  /**
   * Close the link.
   *
   * Revoking does not delete: the date and the reason stay, and they are what answers "why did that address stop working" when the client calls asking.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `revokeProposalShareLink()` instead.
   *
   * This method doesn't expect any request body.
   */
  revokeProposalShareLink$Response(params: RevokeProposalShareLink$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalShareLinkStatusDto>> {
    const obs = revokeProposalShareLink(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Close the link.
   *
   * Revoking does not delete: the date and the reason stay, and they are what answers "why did that address stop working" when the client calls asking.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `revokeProposalShareLink$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  revokeProposalShareLink(params: RevokeProposalShareLink$Params, context?: HttpContext): Observable<ProposalShareLinkStatusDto> {
    const resp = this.revokeProposalShareLink$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalShareLinkStatusDto>): ProposalShareLinkStatusDto => r.body)
    );
  }

  /** Path part for operation `getProposalVersions()` */
  static readonly GetProposalVersionsPath = '/api/v1/opportunities/{opportunityId}/proposals/versions';

  /**
   * Proposal versions of a deal, summarized.
   *
   * Number, status, price and the dates that marked each step — what a timeline needs to be drawn. Items, sections and texts stay out: fetching every version's whole document to draw a timeline would download the document several times over.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getProposalVersions()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalVersions$Response(params: GetProposalVersions$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<ProposalVersionSummaryDto>>> {
    const obs = getProposalVersions(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Proposal versions of a deal, summarized.
   *
   * Number, status, price and the dates that marked each step — what a timeline needs to be drawn. Items, sections and texts stay out: fetching every version's whole document to draw a timeline would download the document several times over.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getProposalVersions$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getProposalVersions(params: GetProposalVersions$Params, context?: HttpContext): Observable<Array<ProposalVersionSummaryDto>> {
    const resp = this.getProposalVersions$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<ProposalVersionSummaryDto>>): Array<ProposalVersionSummaryDto> => r.body)
    );
  }

  /** Path part for operation `acceptProposal()` */
  static readonly AcceptProposalPath = '/api/v1/proposals/{id}/accept';

  /**
   * Accept proposal and close opportunity as won.
   *
   * Accepts a Sent proposal and synchronizes the related opportunity to Won in the same transaction.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `acceptProposal()` instead.
   *
   * This method doesn't expect any request body.
   */
  acceptProposal$Response(params: AcceptProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = acceptProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Accept proposal and close opportunity as won.
   *
   * Accepts a Sent proposal and synchronizes the related opportunity to Won in the same transaction.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `acceptProposal$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  acceptProposal(params: AcceptProposal$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.acceptProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

  /** Path part for operation `rejectProposal()` */
  static readonly RejectProposalPath = '/api/v1/proposals/{id}/reject';

  /**
   * Reject proposal with commercial reason.
   *
   * Rejects a Sent proposal. By default the related opportunity remains Open; set markOpportunityAsLost=true to mark it as Lost in the same transaction.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `rejectProposal()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  rejectProposal$Response(params: RejectProposal$Params, context?: HttpContext): Observable<StrictHttpResponse<ProposalDetailsDto>> {
    const obs = rejectProposal(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reject proposal with commercial reason.
   *
   * Rejects a Sent proposal. By default the related opportunity remains Open; set markOpportunityAsLost=true to mark it as Lost in the same transaction.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `rejectProposal$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  rejectProposal(params: RejectProposal$Params, context?: HttpContext): Observable<ProposalDetailsDto> {
    const resp = this.rejectProposal$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ProposalDetailsDto>): ProposalDetailsDto => r.body)
    );
  }

}
