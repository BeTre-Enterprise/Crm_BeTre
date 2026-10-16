/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { activateOpportunityCategory } from '../fn/opportunities/activate-opportunity-category';
import { ActivateOpportunityCategory$Params } from '../fn/opportunities/activate-opportunity-category';
import { addOpportunityStakeholder } from '../fn/opportunities/add-opportunity-stakeholder';
import { AddOpportunityStakeholder$Params } from '../fn/opportunities/add-opportunity-stakeholder';
import { createOpportunityCategory } from '../fn/opportunities/create-opportunity-category';
import { CreateOpportunityCategory$Params } from '../fn/opportunities/create-opportunity-category';
import { createOpportunityTerm } from '../fn/opportunities/create-opportunity-term';
import { CreateOpportunityTerm$Params } from '../fn/opportunities/create-opportunity-term';
import { deactivateOpportunityCategory } from '../fn/opportunities/deactivate-opportunity-category';
import { DeactivateOpportunityCategory$Params } from '../fn/opportunities/deactivate-opportunity-category';
import { deleteOpportunity } from '../fn/opportunities/delete-opportunity';
import { DeleteOpportunity$Params } from '../fn/opportunities/delete-opportunity';
import { deleteOpportunityCategory } from '../fn/opportunities/delete-opportunity-category';
import { DeleteOpportunityCategory$Params } from '../fn/opportunities/delete-opportunity-category';
import { deleteOpportunityTerm } from '../fn/opportunities/delete-opportunity-term';
import { DeleteOpportunityTerm$Params } from '../fn/opportunities/delete-opportunity-term';
import { getOpportunityCategoryById } from '../fn/opportunities/get-opportunity-category-by-id';
import { GetOpportunityCategoryById$Params } from '../fn/opportunities/get-opportunity-category-by-id';
import { getOpportunityCommercialSummary } from '../fn/opportunities/get-opportunity-commercial-summary';
import { GetOpportunityCommercialSummary$Params } from '../fn/opportunities/get-opportunity-commercial-summary';
import { getOpportunityOverview } from '../fn/opportunities/get-opportunity-overview';
import { GetOpportunityOverview$Params } from '../fn/opportunities/get-opportunity-overview';
import { listOpportunityCategories } from '../fn/opportunities/list-opportunity-categories';
import { ListOpportunityCategories$Params } from '../fn/opportunities/list-opportunity-categories';
import { listOpportunityStakeholders } from '../fn/opportunities/list-opportunity-stakeholders';
import { ListOpportunityStakeholders$Params } from '../fn/opportunities/list-opportunity-stakeholders';
import { listOpportunityTerms } from '../fn/opportunities/list-opportunity-terms';
import { ListOpportunityTerms$Params } from '../fn/opportunities/list-opportunity-terms';
import { OpportunityCategoryDto } from '../models/opportunity-category-dto';
import { OpportunityCommercialSummary } from '../models/opportunity-commercial-summary';
import { OpportunityDto } from '../models/opportunity-dto';
import { OpportunityOverview } from '../models/opportunity-overview';
import { OpportunityStakeholder } from '../models/opportunity-stakeholder';
import { OpportunityTerm } from '../models/opportunity-term';
import { removeOpportunityStakeholder } from '../fn/opportunities/remove-opportunity-stakeholder';
import { RemoveOpportunityStakeholder$Params } from '../fn/opportunities/remove-opportunity-stakeholder';
import { reopenOpportunity } from '../fn/opportunities/reopen-opportunity';
import { ReopenOpportunity$Params } from '../fn/opportunities/reopen-opportunity';
import { updateOpportunityCategory } from '../fn/opportunities/update-opportunity-category';
import { UpdateOpportunityCategory$Params } from '../fn/opportunities/update-opportunity-category';
import { updateOpportunityStakeholder } from '../fn/opportunities/update-opportunity-stakeholder';
import { UpdateOpportunityStakeholder$Params } from '../fn/opportunities/update-opportunity-stakeholder';
import { updateOpportunityTerm } from '../fn/opportunities/update-opportunity-term';
import { UpdateOpportunityTerm$Params } from '../fn/opportunities/update-opportunity-term';

@Injectable({ providedIn: 'root' })
export class OpportunitiesApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listOpportunityCategories()` */
  static readonly ListOpportunityCategoriesPath = '/api/v1/opportunity-categories';

  /**
   * List opportunity categories.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listOpportunityCategories()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityCategories$Response(params?: ListOpportunityCategories$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityCategoryDto>>> {
    const obs = listOpportunityCategories(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List opportunity categories.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listOpportunityCategories$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityCategories(params?: ListOpportunityCategories$Params, context?: HttpContext): Observable<Array<OpportunityCategoryDto>> {
    const resp = this.listOpportunityCategories$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<OpportunityCategoryDto>>): Array<OpportunityCategoryDto> => r.body)
    );
  }

  /** Path part for operation `createOpportunityCategory()` */
  static readonly CreateOpportunityCategoryPath = '/api/v1/opportunity-categories';

  /**
   * Create opportunity category.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createOpportunityCategory()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityCategory$Response(params: CreateOpportunityCategory$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCategoryDto>> {
    const obs = createOpportunityCategory(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create opportunity category.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createOpportunityCategory$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityCategory(params: CreateOpportunityCategory$Params, context?: HttpContext): Observable<OpportunityCategoryDto> {
    const resp = this.createOpportunityCategory$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityCategoryDto>): OpportunityCategoryDto => r.body)
    );
  }

  /** Path part for operation `getOpportunityCategoryById()` */
  static readonly GetOpportunityCategoryByIdPath = '/api/v1/opportunity-categories/{id}';

  /**
   * Get opportunity category.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getOpportunityCategoryById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityCategoryById$Response(params: GetOpportunityCategoryById$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCategoryDto>> {
    const obs = getOpportunityCategoryById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get opportunity category.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getOpportunityCategoryById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityCategoryById(params: GetOpportunityCategoryById$Params, context?: HttpContext): Observable<OpportunityCategoryDto> {
    const resp = this.getOpportunityCategoryById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityCategoryDto>): OpportunityCategoryDto => r.body)
    );
  }

  /** Path part for operation `updateOpportunityCategory()` */
  static readonly UpdateOpportunityCategoryPath = '/api/v1/opportunity-categories/{id}';

  /**
   * Update opportunity category.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateOpportunityCategory()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityCategory$Response(params: UpdateOpportunityCategory$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCategoryDto>> {
    const obs = updateOpportunityCategory(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update opportunity category.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateOpportunityCategory$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityCategory(params: UpdateOpportunityCategory$Params, context?: HttpContext): Observable<OpportunityCategoryDto> {
    const resp = this.updateOpportunityCategory$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityCategoryDto>): OpportunityCategoryDto => r.body)
    );
  }

  /** Path part for operation `deleteOpportunityCategory()` */
  static readonly DeleteOpportunityCategoryPath = '/api/v1/opportunity-categories/{id}';

  /**
   * Delete opportunity category.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted opportunity still points at the row in the database.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteOpportunityCategory()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunityCategory$Response(params: DeleteOpportunityCategory$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteOpportunityCategory(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete opportunity category.
   *
   * Deletes a reference row that was never used. Deactivating is the everyday operation; deleting exists for a row created by mistake. The guard runs in three steps — the lifecycle matrix, then the catalog fallback row, then usage — and the 409 names the dependency and its count. Usage counting ignores the soft-delete query filter, because a soft-deleted opportunity still points at the row in the database.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteOpportunityCategory$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunityCategory(params: DeleteOpportunityCategory$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteOpportunityCategory$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `deactivateOpportunityCategory()` */
  static readonly DeactivateOpportunityCategoryPath = '/api/v1/opportunity-categories/{id}/deactivate';

  /**
   * Deactivate opportunity category.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateOpportunityCategory()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateOpportunityCategory$Response(params: DeactivateOpportunityCategory$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCategoryDto>> {
    const obs = deactivateOpportunityCategory(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate opportunity category.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateOpportunityCategory$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateOpportunityCategory(params: DeactivateOpportunityCategory$Params, context?: HttpContext): Observable<OpportunityCategoryDto> {
    const resp = this.deactivateOpportunityCategory$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityCategoryDto>): OpportunityCategoryDto => r.body)
    );
  }

  /** Path part for operation `activateOpportunityCategory()` */
  static readonly ActivateOpportunityCategoryPath = '/api/v1/opportunity-categories/{id}/activate';

  /**
   * Reactivate opportunity category.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `activateOpportunityCategory()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateOpportunityCategory$Response(params: ActivateOpportunityCategory$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCategoryDto>> {
    const obs = activateOpportunityCategory(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reactivate opportunity category.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `activateOpportunityCategory$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateOpportunityCategory(params: ActivateOpportunityCategory$Params, context?: HttpContext): Observable<OpportunityCategoryDto> {
    const resp = this.activateOpportunityCategory$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityCategoryDto>): OpportunityCategoryDto => r.body)
    );
  }

  /** Path part for operation `deleteOpportunity()` */
  static readonly DeleteOpportunityPath = '/api/v1/opportunities/{id}';

  /**
   * Soft delete opportunity.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteOpportunity()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunity$Response(params: DeleteOpportunity$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteOpportunity(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Soft delete opportunity.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteOpportunity$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunity(params: DeleteOpportunity$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteOpportunity$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `reopenOpportunity()` */
  static readonly ReopenOpportunityPath = '/api/v1/opportunities/{id}/reopen';

  /**
   * Reopen opportunity.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `reopenOpportunity()` instead.
   *
   * This method doesn't expect any request body.
   */
  reopenOpportunity$Response(params: ReopenOpportunity$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
    const obs = reopenOpportunity(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reopen opportunity.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `reopenOpportunity$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  reopenOpportunity(params: ReopenOpportunity$Params, context?: HttpContext): Observable<OpportunityDto> {
    const resp = this.reopenOpportunity$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityDto>): OpportunityDto => r.body)
    );
  }

  /** Path part for operation `getOpportunityOverview()` */
  static readonly GetOpportunityOverviewPath = '/api/v1/opportunities/{id}/overview';

  /**
   * The whole deal for its screen.
   *
   * Company, involved contacts, owner, stage and status, current commercial terms, weighted value, origin and category, upcoming activities, estimate and proposal summaries, stage history with time spent in each step, and the leads that originated it.
   * Estimates and proposals come as summaries, not documents: the screen needs to know that proposal v3 was sent and what it is worth, not its text. Stage history comes from the history table — the current state only knows where the deal is now, not for how long, and "stuck in the same stage since March" has no answer in it.
   * Weighted value exists only when both value and probability do: showing the full value as a forecast would be adding wishes to the pipeline.
   * The timeline is not embedded; it is paginated and has its own endpoint.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getOpportunityOverview()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityOverview$Response(params: GetOpportunityOverview$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityOverview>> {
    const obs = getOpportunityOverview(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The whole deal for its screen.
   *
   * Company, involved contacts, owner, stage and status, current commercial terms, weighted value, origin and category, upcoming activities, estimate and proposal summaries, stage history with time spent in each step, and the leads that originated it.
   * Estimates and proposals come as summaries, not documents: the screen needs to know that proposal v3 was sent and what it is worth, not its text. Stage history comes from the history table — the current state only knows where the deal is now, not for how long, and "stuck in the same stage since March" has no answer in it.
   * Weighted value exists only when both value and probability do: showing the full value as a forecast would be adding wishes to the pipeline.
   * The timeline is not embedded; it is paginated and has its own endpoint.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getOpportunityOverview$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityOverview(params: GetOpportunityOverview$Params, context?: HttpContext): Observable<OpportunityOverview> {
    const resp = this.getOpportunityOverview$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityOverview>): OpportunityOverview => r.body)
    );
  }

  /** Path part for operation `listOpportunityStakeholders()` */
  static readonly ListOpportunityStakeholdersPath = '/api/v1/opportunities/{id}/stakeholders';

  /**
   * Who takes part in the deal, and how.
   *
   * The opportunity had a primaryContactId and nothing else. A real deal has who signs, who uses it, who evaluates it technically and who blocks it in procurement — and when the negotiation stalls, "who do we talk to now?" had no answer in the CRM.
   * The main interlocutor comes first. A deactivated contact is still listed: deactivating a person cannot rewrite who ran a deal that closed last year.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listOpportunityStakeholders()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityStakeholders$Response(params: ListOpportunityStakeholders$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityStakeholder>>> {
    const obs = listOpportunityStakeholders(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Who takes part in the deal, and how.
   *
   * The opportunity had a primaryContactId and nothing else. A real deal has who signs, who uses it, who evaluates it technically and who blocks it in procurement — and when the negotiation stalls, "who do we talk to now?" had no answer in the CRM.
   * The main interlocutor comes first. A deactivated contact is still listed: deactivating a person cannot rewrite who ran a deal that closed last year.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listOpportunityStakeholders$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityStakeholders(params: ListOpportunityStakeholders$Params, context?: HttpContext): Observable<Array<OpportunityStakeholder>> {
    const resp = this.listOpportunityStakeholders$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<OpportunityStakeholder>>): Array<OpportunityStakeholder> => r.body)
    );
  }

  /** Path part for operation `addOpportunityStakeholder()` */
  static readonly AddOpportunityStakeholderPath = '/api/v1/opportunities/{id}/stakeholders';

  /**
   * Add someone to the deal.
   *
   * The first stakeholder becomes the main interlocutor on its own: a deal with one person and no interlocutor would be a distinction without a difference.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `addOpportunityStakeholder()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  addOpportunityStakeholder$Response(params: AddOpportunityStakeholder$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStakeholder>> {
    const obs = addOpportunityStakeholder(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Add someone to the deal.
   *
   * The first stakeholder becomes the main interlocutor on its own: a deal with one person and no interlocutor would be a distinction without a difference.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `addOpportunityStakeholder$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  addOpportunityStakeholder(params: AddOpportunityStakeholder$Params, context?: HttpContext): Observable<OpportunityStakeholder> {
    const resp = this.addOpportunityStakeholder$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityStakeholder>): OpportunityStakeholder => r.body)
    );
  }

  /** Path part for operation `updateOpportunityStakeholder()` */
  static readonly UpdateOpportunityStakeholderPath = '/api/v1/opportunities/{id}/stakeholders/{stakeholderId}';

  /**
   * Change a stakeholder's role, notes or primacy.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateOpportunityStakeholder()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityStakeholder$Response(params: UpdateOpportunityStakeholder$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityStakeholder>> {
    const obs = updateOpportunityStakeholder(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Change a stakeholder's role, notes or primacy.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateOpportunityStakeholder$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityStakeholder(params: UpdateOpportunityStakeholder$Params, context?: HttpContext): Observable<OpportunityStakeholder> {
    const resp = this.updateOpportunityStakeholder$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityStakeholder>): OpportunityStakeholder => r.body)
    );
  }

  /** Path part for operation `removeOpportunityStakeholder()` */
  static readonly RemoveOpportunityStakeholderPath = '/api/v1/opportunities/{id}/stakeholders/{stakeholderId}';

  /**
   * Remove someone from the deal.
   *
   * Removing the main interlocutor leaves the deal without one, and the legacy primaryContactId projection is cleared with it — it cannot keep pointing at someone who left.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `removeOpportunityStakeholder()` instead.
   *
   * This method doesn't expect any request body.
   */
  removeOpportunityStakeholder$Response(params: RemoveOpportunityStakeholder$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = removeOpportunityStakeholder(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Remove someone from the deal.
   *
   * Removing the main interlocutor leaves the deal without one, and the legacy primaryContactId projection is cleared with it — it cannot keep pointing at someone who left.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `removeOpportunityStakeholder$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  removeOpportunityStakeholder(params: RemoveOpportunityStakeholder$Params, context?: HttpContext): Observable<void> {
    const resp = this.removeOpportunityStakeholder$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `getOpportunityCommercialSummary()` */
  static readonly GetOpportunityCommercialSummaryPath = '/api/v1/opportunities/{id}/commercial-summary';

  /**
   * MRR, ARR, TCV and weighted forecast of a deal.
   *
   * The sum is done on the server and comes back ready. The weighted pipeline used to be computed in the frontend; with recurring terms, every screen repeating the formula would land on a slightly different number.
   * ARR is not TCV, and an open-ended contract has no TCV — the field comes back null with isTcvIndeterminate, instead of adding up a horizon nobody agreed to.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getOpportunityCommercialSummary()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityCommercialSummary$Response(params: GetOpportunityCommercialSummary$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityCommercialSummary>> {
    const obs = getOpportunityCommercialSummary(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * MRR, ARR, TCV and weighted forecast of a deal.
   *
   * The sum is done on the server and comes back ready. The weighted pipeline used to be computed in the frontend; with recurring terms, every screen repeating the formula would land on a slightly different number.
   * ARR is not TCV, and an open-ended contract has no TCV — the field comes back null with isTcvIndeterminate, instead of adding up a horizon nobody agreed to.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getOpportunityCommercialSummary$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityCommercialSummary(params: GetOpportunityCommercialSummary$Params, context?: HttpContext): Observable<OpportunityCommercialSummary> {
    const resp = this.getOpportunityCommercialSummary$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityCommercialSummary>): OpportunityCommercialSummary => r.body)
    );
  }

  /** Path part for operation `listOpportunityTerms()` */
  static readonly ListOpportunityTermsPath = '/api/v1/opportunities/{id}/terms';

  /**
   * The commercial terms of a deal.
   *
   * A deal has several terms — setup, monthly fee, unpaid pilot — and each states its own nature, amount and duration. ExpectedValue plus a recurrence enum could not write the deal that is actually sold: "R$ 15,000 setup and R$ 3,000 monthly for 12 months" had to collapse into a single number, and whoever read it later could not tell which.
   * The derived summary (MRR, ARR, TCV, forecast) does not come from here: it is computed by a central service so there are never two answers to the same sum. This is also not billing — no instalment, invoice or receivable is created from a term.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listOpportunityTerms()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityTerms$Response(params: ListOpportunityTerms$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityTerm>>> {
    const obs = listOpportunityTerms(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The commercial terms of a deal.
   *
   * A deal has several terms — setup, monthly fee, unpaid pilot — and each states its own nature, amount and duration. ExpectedValue plus a recurrence enum could not write the deal that is actually sold: "R$ 15,000 setup and R$ 3,000 monthly for 12 months" had to collapse into a single number, and whoever read it later could not tell which.
   * The derived summary (MRR, ARR, TCV, forecast) does not come from here: it is computed by a central service so there are never two answers to the same sum. This is also not billing — no instalment, invoice or receivable is created from a term.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listOpportunityTerms$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listOpportunityTerms(params: ListOpportunityTerms$Params, context?: HttpContext): Observable<Array<OpportunityTerm>> {
    const resp = this.listOpportunityTerms$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<OpportunityTerm>>): Array<OpportunityTerm> => r.body)
    );
  }

  /** Path part for operation `createOpportunityTerm()` */
  static readonly CreateOpportunityTermPath = '/api/v1/opportunities/{id}/terms';

  /**
   * Add a commercial term.
   *
   * Validation belongs to the domain: a recurring term must say until when (end date, cycle count or indefinite, never two of them), a custom frequency requires its interval, a financial term requires a positive amount, and a non-financial one requires the counterpart type and its description — and never carries an amount.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createOpportunityTerm()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityTerm$Response(params: CreateOpportunityTerm$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityTerm>> {
    const obs = createOpportunityTerm(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Add a commercial term.
   *
   * Validation belongs to the domain: a recurring term must say until when (end date, cycle count or indefinite, never two of them), a custom frequency requires its interval, a financial term requires a positive amount, and a non-financial one requires the counterpart type and its description — and never carries an amount.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createOpportunityTerm$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createOpportunityTerm(params: CreateOpportunityTerm$Params, context?: HttpContext): Observable<OpportunityTerm> {
    const resp = this.createOpportunityTerm$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityTerm>): OpportunityTerm => r.body)
    );
  }

  /** Path part for operation `updateOpportunityTerm()` */
  static readonly UpdateOpportunityTermPath = '/api/v1/opportunities/{id}/terms/{termId}';

  /**
   * Replace a commercial term.
   *
   * Changing the nature clears the fields of the previous one: a term that became one-time keeps no frequency or cycle count behind, which would make any sum read it as still recurring.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateOpportunityTerm()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityTerm$Response(params: UpdateOpportunityTerm$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityTerm>> {
    const obs = updateOpportunityTerm(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Replace a commercial term.
   *
   * Changing the nature clears the fields of the previous one: a term that became one-time keeps no frequency or cycle count behind, which would make any sum read it as still recurring.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateOpportunityTerm$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateOpportunityTerm(params: UpdateOpportunityTerm$Params, context?: HttpContext): Observable<OpportunityTerm> {
    const resp = this.updateOpportunityTerm$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityTerm>): OpportunityTerm => r.body)
    );
  }

  /** Path part for operation `deleteOpportunityTerm()` */
  static readonly DeleteOpportunityTermPath = '/api/v1/opportunities/{id}/terms/{termId}';

  /**
   * Remove a commercial term.
   *
   * Physical removal: a term is what is agreed now, not a historical record. What happened to the deal stays on the timeline, and what was presented to the client stays frozen in the proposal, which keeps its own copy.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteOpportunityTerm()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunityTerm$Response(params: DeleteOpportunityTerm$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteOpportunityTerm(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Remove a commercial term.
   *
   * Physical removal: a term is what is agreed now, not a historical record. What happened to the deal stays on the timeline, and what was presented to the client stays frozen in the proposal, which keeps its own copy.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteOpportunityTerm$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteOpportunityTerm(params: DeleteOpportunityTerm$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteOpportunityTerm$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

}
