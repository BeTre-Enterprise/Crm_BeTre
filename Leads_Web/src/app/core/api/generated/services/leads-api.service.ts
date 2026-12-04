/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { convertLead } from '../fn/leads/convert-lead';
import { ConvertLead$Params } from '../fn/leads/convert-lead';
import { DuplicateCandidatesResponse } from '../models/duplicate-candidates-response';
import { explainLeadScore } from '../fn/leads/explain-lead-score';
import { ExplainLeadScore$Params } from '../fn/leads/explain-lead-score';
import { findLeadsConvertedInto } from '../fn/leads/find-leads-converted-into';
import { FindLeadsConvertedInto$Params } from '../fn/leads/find-leads-converted-into';
import { getLeadConversionSuggestions } from '../fn/leads/get-lead-conversion-suggestions';
import { GetLeadConversionSuggestions$Params } from '../fn/leads/get-lead-conversion-suggestions';
import { LeadAdminDetails } from '../models/lead-admin-details';
import { LeadAdminListItem } from '../models/lead-admin-list-item';
import { LeadConversionResult } from '../models/lead-conversion-result';
import { LeadConversionSuggestions } from '../models/lead-conversion-suggestions';
import { LeadRescoreResult } from '../models/lead-rescore-result';
import { LeadScoreExplanation } from '../models/lead-score-explanation';
import { MergePreviewResult } from '../models/merge-preview-result';
import { preflightLeadDuplicates } from '../fn/leads/preflight-lead-duplicates';
import { PreflightLeadDuplicates$Params } from '../fn/leads/preflight-lead-duplicates';
import { previewLeadMerge } from '../fn/leads/preview-lead-merge';
import { PreviewLeadMerge$Params } from '../fn/leads/preview-lead-merge';
import { rescoreLeads } from '../fn/leads/rescore-leads';
import { RescoreLeads$Params } from '../fn/leads/rescore-leads';
import { setLeadPriority } from '../fn/leads/set-lead-priority';
import { SetLeadPriority$Params } from '../fn/leads/set-lead-priority';
import { getLeadWhatsApp } from '../fn/leads/get-lead-whats-app';
import { GetLeadWhatsApp$Params } from '../fn/leads/get-lead-whats-app';
import { LeadWhatsAppMessage } from '../models/lead-whats-app-message';
import { LeadWhatsAppStatus } from '../models/lead-whats-app-status';
import { sendLeadWhatsAppMessage } from '../fn/leads/send-lead-whats-app-message';
import { SendLeadWhatsAppMessage$Params } from '../fn/leads/send-lead-whats-app-message';

@Injectable({ providedIn: 'root' })
export class LeadsApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `findLeadsConvertedInto()` */
  static readonly FindLeadsConvertedIntoPath = '/api/v1/admin/leads/converted-into';

  /**
   * The lead a company, contact or opportunity came from.
   *
   * The way back is a query, not a column on each entity: a company receives different leads over the years, and storing "the originating lead" on it would pick one and hide the others. That is why it returns a list.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `findLeadsConvertedInto()` instead.
   *
   * This method doesn't expect any request body.
   */
  findLeadsConvertedInto$Response(params?: FindLeadsConvertedInto$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<LeadAdminListItem>>> {
    const obs = findLeadsConvertedInto(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The lead a company, contact or opportunity came from.
   *
   * The way back is a query, not a column on each entity: a company receives different leads over the years, and storing "the originating lead" on it would pick one and hide the others. That is why it returns a list.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `findLeadsConvertedInto$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  findLeadsConvertedInto(params?: FindLeadsConvertedInto$Params, context?: HttpContext): Observable<Array<LeadAdminListItem>> {
    const resp = this.findLeadsConvertedInto$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<LeadAdminListItem>>): Array<LeadAdminListItem> => r.body)
    );
  }

  /** Path part for operation `preflightLeadDuplicates()` */
  static readonly PreflightLeadDuplicatesPath = '/api/v1/admin/leads/duplicates/preflight';

  /**
   * Check for duplicates before the record exists.
   *
   * Same matcher the deduplication module uses. Two implementations of the same rules drift apart on the first change, and that drift is exactly what the module exists to prevent.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `preflightLeadDuplicates()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  preflightLeadDuplicates$Response(params: PreflightLeadDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
    const obs = preflightLeadDuplicates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Check for duplicates before the record exists.
   *
   * Same matcher the deduplication module uses. Two implementations of the same rules drift apart on the first change, and that drift is exactly what the module exists to prevent.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `preflightLeadDuplicates$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  preflightLeadDuplicates(params: PreflightLeadDuplicates$Params, context?: HttpContext): Observable<DuplicateCandidatesResponse> {
    const resp = this.preflightLeadDuplicates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<DuplicateCandidatesResponse>): DuplicateCandidatesResponse => r.body)
    );
  }

  /** Path part for operation `previewLeadMerge()` */
  static readonly PreviewLeadMergePath = '/api/v1/admin/leads/{winnerId}/merge/preview';

  /**
   * Impact of the merge, before executing it.
   *
   * Pure read, and it takes the same capability as the merge: whoever cannot unify does not need a side-by-side portrait of two records.
   * A merge is logically destructive — the loser leaves circulation and the relationships change owner — and there is no undo. Confirming without seeing the impact is confirming in the dark. The response carries a previewToken; sending it back on the merge turns a confirmation over changed state into a conflict instead of a silent execution.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `previewLeadMerge()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  previewLeadMerge$Response(params: PreviewLeadMerge$Params, context?: HttpContext): Observable<StrictHttpResponse<MergePreviewResult>> {
    const obs = previewLeadMerge(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Impact of the merge, before executing it.
   *
   * Pure read, and it takes the same capability as the merge: whoever cannot unify does not need a side-by-side portrait of two records.
   * A merge is logically destructive — the loser leaves circulation and the relationships change owner — and there is no undo. Confirming without seeing the impact is confirming in the dark. The response carries a previewToken; sending it back on the merge turns a confirmation over changed state into a conflict instead of a silent execution.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `previewLeadMerge$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  previewLeadMerge(params: PreviewLeadMerge$Params, context?: HttpContext): Observable<MergePreviewResult> {
    const resp = this.previewLeadMerge$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<MergePreviewResult>): MergePreviewResult => r.body)
    );
  }

  /** Path part for operation `setLeadPriority()` */
  static readonly SetLeadPriorityPath = '/api/v1/admin/leads/{id}/priority';

  /**
   * Set the lead's commercial priority.
   *
   * Its own endpoint, and not a field on the edit PUT, because prioritising happens in the queue without opening the record — and because the audit log then reads "changed the priority" instead of "edited the lead". Never touches the score.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `setLeadPriority()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  setLeadPriority$Response(params: SetLeadPriority$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
    const obs = setLeadPriority(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Set the lead's commercial priority.
   *
   * Its own endpoint, and not a field on the edit PUT, because prioritising happens in the queue without opening the record — and because the audit log then reads "changed the priority" instead of "edited the lead". Never touches the score.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `setLeadPriority$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  setLeadPriority(params: SetLeadPriority$Params, context?: HttpContext): Observable<LeadAdminDetails> {
    const resp = this.setLeadPriority$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadAdminDetails>): LeadAdminDetails => r.body)
    );
  }

  /** Path part for operation `explainLeadScore()` */
  static readonly ExplainLeadScorePath = '/api/v1/admin/leads/{id}/score';

  /**
   * Explain the lead score field by field.
   *
   * Pure read: it neither recalculates nor stores. A GET that writes is a surprise, and a surprise in a read only shows up when someone opens the screen twice and sees two different numbers.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `explainLeadScore()` instead.
   *
   * This method doesn't expect any request body.
   */
  explainLeadScore$Response(params: ExplainLeadScore$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadScoreExplanation>> {
    const obs = explainLeadScore(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Explain the lead score field by field.
   *
   * Pure read: it neither recalculates nor stores. A GET that writes is a surprise, and a surprise in a read only shows up when someone opens the screen twice and sees two different numbers.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `explainLeadScore$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  explainLeadScore(params: ExplainLeadScore$Params, context?: HttpContext): Observable<LeadScoreExplanation> {
    const resp = this.explainLeadScore$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadScoreExplanation>): LeadScoreExplanation => r.body)
    );
  }

  /** Path part for operation `rescoreLeads()` */
  static readonly RescoreLeadsPath = '/api/v1/admin/leads/rescore';

  /**
   * Rescore leads left on an older rules version.
   *
   * Batched and capped: the database holds real data, and an unbounded sweep locks the leads table in the middle of the working day. The response says how many are left so the operator knows to call again, instead of finding out from a wrong queue the next morning.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `rescoreLeads()` instead.
   *
   * This method doesn't expect any request body.
   */
  rescoreLeads$Response(params?: RescoreLeads$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadRescoreResult>> {
    const obs = rescoreLeads(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Rescore leads left on an older rules version.
   *
   * Batched and capped: the database holds real data, and an unbounded sweep locks the leads table in the middle of the working day. The response says how many are left so the operator knows to call again, instead of finding out from a wrong queue the next morning.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `rescoreLeads$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  rescoreLeads(params?: RescoreLeads$Params, context?: HttpContext): Observable<LeadRescoreResult> {
    const resp = this.rescoreLeads$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadRescoreResult>): LeadRescoreResult => r.body)
    );
  }

  /** Path part for operation `getLeadConversionSuggestions()` */
  static readonly GetLeadConversionSuggestionsPath = '/api/v1/admin/leads/{id}/conversion-suggestions';

  /**
   * Existing company and contact the conversion should reuse.
   *
   * Conversion already accepted an existing companyId and contactId; what was missing was the suggestion. Without it, whoever converts has to remember to search for the company first — and whoever forgets creates the second one.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getLeadConversionSuggestions()` instead.
   *
   * This method doesn't expect any request body.
   */
  getLeadConversionSuggestions$Response(params: GetLeadConversionSuggestions$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadConversionSuggestions>> {
    const obs = getLeadConversionSuggestions(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Existing company and contact the conversion should reuse.
   *
   * Conversion already accepted an existing companyId and contactId; what was missing was the suggestion. Without it, whoever converts has to remember to search for the company first — and whoever forgets creates the second one.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getLeadConversionSuggestions$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getLeadConversionSuggestions(params: GetLeadConversionSuggestions$Params, context?: HttpContext): Observable<LeadConversionSuggestions> {
    const resp = this.getLeadConversionSuggestions$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadConversionSuggestions>): LeadConversionSuggestions => r.body)
    );
  }

  /** Path part for operation `convertLead()` */
  static readonly ConvertLeadPath = '/api/v1/admin/leads/{id}/convert';

  /**
   * Convert the lead into company, contact and optionally an opportunity.
   *
   * Semantically replaces qualify, which always created an opportunity. Not every qualified lead has a deal: the contact who introduces themselves today and comes back next year is a legitimate CRM account, and forcing an opportunity to record them fills the pipeline with rows that were never a deal — the forecast starts adding up intent.
   * Repeating returns 409. The already-converted ids live on the lead itself (convertedCompanyId, convertedContactId, convertedOpportunityId), so whoever got the conflict reaches what exists without guessing.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `convertLead()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  convertLead$Response(params: ConvertLead$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadConversionResult>> {
    const obs = convertLead(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Convert the lead into company, contact and optionally an opportunity.
   *
   * Semantically replaces qualify, which always created an opportunity. Not every qualified lead has a deal: the contact who introduces themselves today and comes back next year is a legitimate CRM account, and forcing an opportunity to record them fills the pipeline with rows that were never a deal — the forecast starts adding up intent.
   * Repeating returns 409. The already-converted ids live on the lead itself (convertedCompanyId, convertedContactId, convertedOpportunityId), so whoever got the conflict reaches what exists without guessing.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `convertLead$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  convertLead(params: ConvertLead$Params, context?: HttpContext): Observable<LeadConversionResult> {
    const resp = this.convertLead$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadConversionResult>): LeadConversionResult => r.body)
    );
  }


  /** Path part for operation `getLeadWhatsApp()` */
  static readonly GetLeadWhatsAppPath = '/api/v1/admin/leads/{id}/whatsapp';

  /**
   * WhatsApp conversation of the lead.
   *
   * Messages exchanged after the bot handed the lead over, plus whether the 24 h service window is open. Leads that did not come from the BeTre number return `available: false`.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getLeadWhatsApp()` instead.
   *
   * This method doesn't expect any request body.
   */
  getLeadWhatsApp$Response(params: GetLeadWhatsApp$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadWhatsAppStatus>> {
    const obs = getLeadWhatsApp(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * WhatsApp conversation of the lead.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getLeadWhatsApp$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getLeadWhatsApp(params: GetLeadWhatsApp$Params, context?: HttpContext): Observable<LeadWhatsAppStatus> {
    const resp = this.getLeadWhatsApp$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadWhatsAppStatus>): LeadWhatsAppStatus => r.body)
    );
  }

  /** Path part for operation `sendLeadWhatsAppMessage()` */
  static readonly SendLeadWhatsAppMessagePath = '/api/v1/admin/leads/{id}/whatsapp/messages';

  /**
   * Reply to the client on WhatsApp from the BeTre number.
   *
   * Free text only inside the 24 h service window. 409 when the window is closed, the client opted out or WhatsApp is disabled; 502 when Meta refuses the message (the activity stays cancelled with the reason).
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `sendLeadWhatsAppMessage()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  sendLeadWhatsAppMessage$Response(params: SendLeadWhatsAppMessage$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadWhatsAppMessage>> {
    const obs = sendLeadWhatsAppMessage(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reply to the client on WhatsApp from the BeTre number.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `sendLeadWhatsAppMessage$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  sendLeadWhatsAppMessage(params: SendLeadWhatsAppMessage$Params, context?: HttpContext): Observable<LeadWhatsAppMessage> {
    const resp = this.sendLeadWhatsAppMessage$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadWhatsAppMessage>): LeadWhatsAppMessage => r.body)
    );
  }

}
