/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { CompanyOverview } from '../models/company-overview';
import { DuplicateCandidatesResponse } from '../models/duplicate-candidates-response';
import { getCompanyOverview } from '../fn/companies/get-company-overview';
import { GetCompanyOverview$Params } from '../fn/companies/get-company-overview';
import { MergePreviewResult } from '../models/merge-preview-result';
import { preflightCompanyDuplicates } from '../fn/companies/preflight-company-duplicates';
import { PreflightCompanyDuplicates$Params } from '../fn/companies/preflight-company-duplicates';
import { previewCompanyMerge } from '../fn/companies/preview-company-merge';
import { PreviewCompanyMerge$Params } from '../fn/companies/preview-company-merge';

@Injectable({ providedIn: 'root' })
export class CompaniesApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `preflightCompanyDuplicates()` */
  static readonly PreflightCompanyDuplicatesPath = '/api/v1/companies/duplicates/preflight';

  /**
   * Check for duplicates before the record exists.
   *
   * A repeated CNPJ blocks because it is identity; similar names and shared domains only warn.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `preflightCompanyDuplicates()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  preflightCompanyDuplicates$Response(params: PreflightCompanyDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
    const obs = preflightCompanyDuplicates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Check for duplicates before the record exists.
   *
   * A repeated CNPJ blocks because it is identity; similar names and shared domains only warn.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `preflightCompanyDuplicates$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  preflightCompanyDuplicates(params: PreflightCompanyDuplicates$Params, context?: HttpContext): Observable<DuplicateCandidatesResponse> {
    const resp = this.preflightCompanyDuplicates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<DuplicateCandidatesResponse>): DuplicateCandidatesResponse => r.body)
    );
  }

  /** Path part for operation `getCompanyOverview()` */
  static readonly GetCompanyOverviewPath = '/api/v1/companies/{id}/overview';

  /**
   * The account in one response.
   *
   * Everything the account screen needs for its first paint: summary, owner, commercial metrics and short lists of contacts, opportunities, upcoming activities, originating leads, estimates and proposals.
   * The lists are deliberately short. "All opportunities of this account" is a legitimate question with its own paginated endpoint; embedding them here would let an account with two hundred deals bring down the screen that exists to read it. The timeline is not embedded either — unbounded history inside an overview is the same mistake with another name.
   * Metrics are commercial values — what is being negotiated and what was contracted. Operational finance (invoiced, received, overdue) is a different question, from a different system, and answering it halfway would be worse than not answering.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCompanyOverview()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCompanyOverview$Response(params: GetCompanyOverview$Params, context?: HttpContext): Observable<StrictHttpResponse<CompanyOverview>> {
    const obs = getCompanyOverview(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * The account in one response.
   *
   * Everything the account screen needs for its first paint: summary, owner, commercial metrics and short lists of contacts, opportunities, upcoming activities, originating leads, estimates and proposals.
   * The lists are deliberately short. "All opportunities of this account" is a legitimate question with its own paginated endpoint; embedding them here would let an account with two hundred deals bring down the screen that exists to read it. The timeline is not embedded either — unbounded history inside an overview is the same mistake with another name.
   * Metrics are commercial values — what is being negotiated and what was contracted. Operational finance (invoiced, received, overdue) is a different question, from a different system, and answering it halfway would be worse than not answering.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCompanyOverview$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCompanyOverview(params: GetCompanyOverview$Params, context?: HttpContext): Observable<CompanyOverview> {
    const resp = this.getCompanyOverview$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CompanyOverview>): CompanyOverview => r.body)
    );
  }

  /** Path part for operation `previewCompanyMerge()` */
  static readonly PreviewCompanyMergePath = '/api/v1/companies/{winnerId}/merge/preview';

  /**
   * Impact of the merge, before executing it.
   *
   * Pure read, and it takes the same capability as the merge: whoever cannot unify does not need a side-by-side portrait of two records.
   * A merge is logically destructive — the loser leaves circulation and the relationships change owner — and there is no undo. Confirming without seeing the impact is confirming in the dark. The response carries a previewToken; sending it back on the merge turns a confirmation over changed state into a conflict instead of a silent execution.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `previewCompanyMerge()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  previewCompanyMerge$Response(params: PreviewCompanyMerge$Params, context?: HttpContext): Observable<StrictHttpResponse<MergePreviewResult>> {
    const obs = previewCompanyMerge(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Impact of the merge, before executing it.
   *
   * Pure read, and it takes the same capability as the merge: whoever cannot unify does not need a side-by-side portrait of two records.
   * A merge is logically destructive — the loser leaves circulation and the relationships change owner — and there is no undo. Confirming without seeing the impact is confirming in the dark. The response carries a previewToken; sending it back on the merge turns a confirmation over changed state into a conflict instead of a silent execution.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `previewCompanyMerge$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  previewCompanyMerge(params: PreviewCompanyMerge$Params, context?: HttpContext): Observable<MergePreviewResult> {
    const resp = this.previewCompanyMerge$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<MergePreviewResult>): MergePreviewResult => r.body)
    );
  }

}
