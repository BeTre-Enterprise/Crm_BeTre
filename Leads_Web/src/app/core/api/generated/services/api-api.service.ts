/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { AccessInviteResultDto } from '../models/access-invite-result-dto';
import { activateUser } from '../fn/operations/activate-user';
import { ActivateUser$Params } from '../fn/operations/activate-user';
import { ActivityDto } from '../models/activity-dto';
import { adminCheck } from '../fn/operations/admin-check';
import { AdminCheck$Params } from '../fn/operations/admin-check';
import { analyticsConversion } from '../fn/operations/analytics-conversion';
import { AnalyticsConversion$Params } from '../fn/operations/analytics-conversion';
import { analyticsPipeline } from '../fn/operations/analytics-pipeline';
import { AnalyticsPipeline$Params } from '../fn/operations/analytics-pipeline';
import { anonymizeLgpdDataSubject } from '../fn/operations/anonymize-lgpd-data-subject';
import { AnonymizeLgpdDataSubject$Params } from '../fn/operations/anonymize-lgpd-data-subject';
import { apiV1ActivitiesGet } from '../fn/operations/api-v-1-activities-get';
import { ApiV1ActivitiesGet$Params } from '../fn/operations/api-v-1-activities-get';
import { apiV1ActivitiesIdCancelPost } from '../fn/operations/api-v-1-activities-id-cancel-post';
import { ApiV1ActivitiesIdCancelPost$Params } from '../fn/operations/api-v-1-activities-id-cancel-post';
import { apiV1ActivitiesIdCompletePost } from '../fn/operations/api-v-1-activities-id-complete-post';
import { ApiV1ActivitiesIdCompletePost$Params } from '../fn/operations/api-v-1-activities-id-complete-post';
import { apiV1ActivitiesIdGet } from '../fn/operations/api-v-1-activities-id-get';
import { ApiV1ActivitiesIdGet$Params } from '../fn/operations/api-v-1-activities-id-get';
import { apiV1ActivitiesIdPut } from '../fn/operations/api-v-1-activities-id-put';
import { ApiV1ActivitiesIdPut$Params } from '../fn/operations/api-v-1-activities-id-put';
import { apiV1ActivitiesIdStartPost } from '../fn/operations/api-v-1-activities-id-start-post';
import { ApiV1ActivitiesIdStartPost$Params } from '../fn/operations/api-v-1-activities-id-start-post';
import { apiV1ActivitiesPost } from '../fn/operations/api-v-1-activities-post';
import { ApiV1ActivitiesPost$Params } from '../fn/operations/api-v-1-activities-post';
import { apiV1AdminLeadsGet } from '../fn/operations/api-v-1-admin-leads-get';
import { ApiV1AdminLeadsGet$Params } from '../fn/operations/api-v-1-admin-leads-get';
import { apiV1AdminLeadsIdAssignOwnerPost } from '../fn/operations/api-v-1-admin-leads-id-assign-owner-post';
import { ApiV1AdminLeadsIdAssignOwnerPost$Params } from '../fn/operations/api-v-1-admin-leads-id-assign-owner-post';
import { apiV1AdminLeadsIdDelete } from '../fn/operations/api-v-1-admin-leads-id-delete';
import { ApiV1AdminLeadsIdDelete$Params } from '../fn/operations/api-v-1-admin-leads-id-delete';
import { apiV1AdminLeadsIdDiscardPost } from '../fn/operations/api-v-1-admin-leads-id-discard-post';
import { ApiV1AdminLeadsIdDiscardPost$Params } from '../fn/operations/api-v-1-admin-leads-id-discard-post';
import { apiV1AdminLeadsIdGet } from '../fn/operations/api-v-1-admin-leads-id-get';
import { ApiV1AdminLeadsIdGet$Params } from '../fn/operations/api-v-1-admin-leads-id-get';
import { apiV1AdminLeadsIdMarkProcessedPost } from '../fn/operations/api-v-1-admin-leads-id-mark-processed-post';
import { ApiV1AdminLeadsIdMarkProcessedPost$Params } from '../fn/operations/api-v-1-admin-leads-id-mark-processed-post';
import { apiV1AdminLeadsIdPut } from '../fn/operations/api-v-1-admin-leads-id-put';
import { ApiV1AdminLeadsIdPut$Params } from '../fn/operations/api-v-1-admin-leads-id-put';
import { apiV1AdminLeadsIdQualifyPost } from '../fn/operations/api-v-1-admin-leads-id-qualify-post';
import { ApiV1AdminLeadsIdQualifyPost$Params } from '../fn/operations/api-v-1-admin-leads-id-qualify-post';
import { apiV1AdminLeadsPost } from '../fn/operations/api-v-1-admin-leads-post';
import { ApiV1AdminLeadsPost$Params } from '../fn/operations/api-v-1-admin-leads-post';
import { apiV1CompaniesCompanyIdContactsGet } from '../fn/operations/api-v-1-companies-company-id-contacts-get';
import { ApiV1CompaniesCompanyIdContactsGet$Params } from '../fn/operations/api-v-1-companies-company-id-contacts-get';
import { apiV1CompaniesGet } from '../fn/operations/api-v-1-companies-get';
import { ApiV1CompaniesGet$Params } from '../fn/operations/api-v-1-companies-get';
import { apiV1CompaniesIdArchivePost } from '../fn/operations/api-v-1-companies-id-archive-post';
import { ApiV1CompaniesIdArchivePost$Params } from '../fn/operations/api-v-1-companies-id-archive-post';
import { apiV1CompaniesIdGet } from '../fn/operations/api-v-1-companies-id-get';
import { ApiV1CompaniesIdGet$Params } from '../fn/operations/api-v-1-companies-id-get';
import { apiV1CompaniesIdPut } from '../fn/operations/api-v-1-companies-id-put';
import { ApiV1CompaniesIdPut$Params } from '../fn/operations/api-v-1-companies-id-put';
import { apiV1CompaniesIdUnarchivePost } from '../fn/operations/api-v-1-companies-id-unarchive-post';
import { ApiV1CompaniesIdUnarchivePost$Params } from '../fn/operations/api-v-1-companies-id-unarchive-post';
import { apiV1CompaniesPost } from '../fn/operations/api-v-1-companies-post';
import { ApiV1CompaniesPost$Params } from '../fn/operations/api-v-1-companies-post';
import { apiV1ContactsGet } from '../fn/operations/api-v-1-contacts-get';
import { ApiV1ContactsGet$Params } from '../fn/operations/api-v-1-contacts-get';
import { apiV1ContactsIdDelete } from '../fn/operations/api-v-1-contacts-id-delete';
import { ApiV1ContactsIdDelete$Params } from '../fn/operations/api-v-1-contacts-id-delete';
import { apiV1ContactsIdGet } from '../fn/operations/api-v-1-contacts-id-get';
import { ApiV1ContactsIdGet$Params } from '../fn/operations/api-v-1-contacts-id-get';
import { apiV1ContactsIdPut } from '../fn/operations/api-v-1-contacts-id-put';
import { ApiV1ContactsIdPut$Params } from '../fn/operations/api-v-1-contacts-id-put';
import { apiV1ContactsPost } from '../fn/operations/api-v-1-contacts-post';
import { ApiV1ContactsPost$Params } from '../fn/operations/api-v-1-contacts-post';
import { apiV1LaborRolesGet } from '../fn/operations/api-v-1-labor-roles-get';
import { ApiV1LaborRolesGet$Params } from '../fn/operations/api-v-1-labor-roles-get';
import { apiV1LaborRolesIdActivatePost } from '../fn/operations/api-v-1-labor-roles-id-activate-post';
import { ApiV1LaborRolesIdActivatePost$Params } from '../fn/operations/api-v-1-labor-roles-id-activate-post';
import { apiV1LaborRolesIdDeactivatePost } from '../fn/operations/api-v-1-labor-roles-id-deactivate-post';
import { ApiV1LaborRolesIdDeactivatePost$Params } from '../fn/operations/api-v-1-labor-roles-id-deactivate-post';
import { apiV1LaborRolesIdGet } from '../fn/operations/api-v-1-labor-roles-id-get';
import { ApiV1LaborRolesIdGet$Params } from '../fn/operations/api-v-1-labor-roles-id-get';
import { apiV1LaborRolesIdPut } from '../fn/operations/api-v-1-labor-roles-id-put';
import { ApiV1LaborRolesIdPut$Params } from '../fn/operations/api-v-1-labor-roles-id-put';
import { apiV1LaborRolesPost } from '../fn/operations/api-v-1-labor-roles-post';
import { ApiV1LaborRolesPost$Params } from '../fn/operations/api-v-1-labor-roles-post';
import { apiV1OpportunitiesGet } from '../fn/operations/api-v-1-opportunities-get';
import { ApiV1OpportunitiesGet$Params } from '../fn/operations/api-v-1-opportunities-get';
import { apiV1OpportunitiesIdGet } from '../fn/operations/api-v-1-opportunities-id-get';
import { ApiV1OpportunitiesIdGet$Params } from '../fn/operations/api-v-1-opportunities-id-get';
import { apiV1OpportunitiesIdMarkLostPost } from '../fn/operations/api-v-1-opportunities-id-mark-lost-post';
import { ApiV1OpportunitiesIdMarkLostPost$Params } from '../fn/operations/api-v-1-opportunities-id-mark-lost-post';
import { apiV1OpportunitiesIdMarkWonPost } from '../fn/operations/api-v-1-opportunities-id-mark-won-post';
import { ApiV1OpportunitiesIdMarkWonPost$Params } from '../fn/operations/api-v-1-opportunities-id-mark-won-post';
import { apiV1OpportunitiesIdPut } from '../fn/operations/api-v-1-opportunities-id-put';
import { ApiV1OpportunitiesIdPut$Params } from '../fn/operations/api-v-1-opportunities-id-put';
import { apiV1OpportunitiesPost } from '../fn/operations/api-v-1-opportunities-post';
import { ApiV1OpportunitiesPost$Params } from '../fn/operations/api-v-1-opportunities-post';
import { apiV1PricingTemplatesGet } from '../fn/operations/api-v-1-pricing-templates-get';
import { ApiV1PricingTemplatesGet$Params } from '../fn/operations/api-v-1-pricing-templates-get';
import { apiV1PricingTemplatesIdActivatePost } from '../fn/operations/api-v-1-pricing-templates-id-activate-post';
import { ApiV1PricingTemplatesIdActivatePost$Params } from '../fn/operations/api-v-1-pricing-templates-id-activate-post';
import { apiV1PricingTemplatesIdDeactivatePost } from '../fn/operations/api-v-1-pricing-templates-id-deactivate-post';
import { ApiV1PricingTemplatesIdDeactivatePost$Params } from '../fn/operations/api-v-1-pricing-templates-id-deactivate-post';
import { apiV1PricingTemplatesIdGet } from '../fn/operations/api-v-1-pricing-templates-id-get';
import { ApiV1PricingTemplatesIdGet$Params } from '../fn/operations/api-v-1-pricing-templates-id-get';
import { apiV1PricingTemplatesIdPut } from '../fn/operations/api-v-1-pricing-templates-id-put';
import { ApiV1PricingTemplatesIdPut$Params } from '../fn/operations/api-v-1-pricing-templates-id-put';
import { apiV1PricingTemplatesPost } from '../fn/operations/api-v-1-pricing-templates-post';
import { ApiV1PricingTemplatesPost$Params } from '../fn/operations/api-v-1-pricing-templates-post';
import { apiV1RateCardCurrentGet } from '../fn/operations/api-v-1-rate-card-current-get';
import { ApiV1RateCardCurrentGet$Params } from '../fn/operations/api-v-1-rate-card-current-get';
import { apiV1RateCardGet } from '../fn/operations/api-v-1-rate-card-get';
import { ApiV1RateCardGet$Params } from '../fn/operations/api-v-1-rate-card-get';
import { apiV1RateCardIdDelete } from '../fn/operations/api-v-1-rate-card-id-delete';
import { ApiV1RateCardIdDelete$Params } from '../fn/operations/api-v-1-rate-card-id-delete';
import { apiV1RateCardIdGet } from '../fn/operations/api-v-1-rate-card-id-get';
import { ApiV1RateCardIdGet$Params } from '../fn/operations/api-v-1-rate-card-id-get';
import { apiV1RateCardIdPut } from '../fn/operations/api-v-1-rate-card-id-put';
import { ApiV1RateCardIdPut$Params } from '../fn/operations/api-v-1-rate-card-id-put';
import { apiV1RateCardPost } from '../fn/operations/api-v-1-rate-card-post';
import { ApiV1RateCardPost$Params } from '../fn/operations/api-v-1-rate-card-post';
import { apiV1ServiceCatalogGet } from '../fn/operations/api-v-1-service-catalog-get';
import { ApiV1ServiceCatalogGet$Params } from '../fn/operations/api-v-1-service-catalog-get';
import { apiV1ServiceCatalogIdActivatePost } from '../fn/operations/api-v-1-service-catalog-id-activate-post';
import { ApiV1ServiceCatalogIdActivatePost$Params } from '../fn/operations/api-v-1-service-catalog-id-activate-post';
import { apiV1ServiceCatalogIdDeactivatePost } from '../fn/operations/api-v-1-service-catalog-id-deactivate-post';
import { ApiV1ServiceCatalogIdDeactivatePost$Params } from '../fn/operations/api-v-1-service-catalog-id-deactivate-post';
import { apiV1ServiceCatalogIdGet } from '../fn/operations/api-v-1-service-catalog-id-get';
import { ApiV1ServiceCatalogIdGet$Params } from '../fn/operations/api-v-1-service-catalog-id-get';
import { apiV1ServiceCatalogIdPut } from '../fn/operations/api-v-1-service-catalog-id-put';
import { ApiV1ServiceCatalogIdPut$Params } from '../fn/operations/api-v-1-service-catalog-id-put';
import { apiV1ServiceCatalogPost } from '../fn/operations/api-v-1-service-catalog-post';
import { ApiV1ServiceCatalogPost$Params } from '../fn/operations/api-v-1-service-catalog-post';
import { approveEstimate } from '../fn/operations/approve-estimate';
import { ApproveEstimate$Params } from '../fn/operations/approve-estimate';
import { AttachmentMetadataDto } from '../models/attachment-metadata-dto';
import { AuthUserDto } from '../models/auth-user-dto';
import { cloneEstimate } from '../fn/operations/clone-estimate';
import { CloneEstimate$Params } from '../fn/operations/clone-estimate';
import { closeRateCardRate } from '../fn/operations/close-rate-card-rate';
import { CloseRateCardRate$Params } from '../fn/operations/close-rate-card-rate';
import { ConversionAnalyticsDto } from '../models/conversion-analytics-dto';
import { createAttachmentMetadata } from '../fn/operations/create-attachment-metadata';
import { CreateAttachmentMetadata$Params } from '../fn/operations/create-attachment-metadata';
import { createEstimate } from '../fn/operations/create-estimate';
import { CreateEstimate$Params } from '../fn/operations/create-estimate';
import { createLead } from '../fn/operations/create-lead';
import { CreateLead$Params } from '../fn/operations/create-lead';
import { createNote } from '../fn/operations/create-note';
import { CreateNote$Params } from '../fn/operations/create-note';
import { createUser } from '../fn/operations/create-user';
import { CreateUser$Params } from '../fn/operations/create-user';
import { CrmMyWorkDto } from '../models/crm-my-work-dto';
import { CrmOverviewDto } from '../models/crm-overview-dto';
import { DataSubjectExportResponse } from '../models/data-subject-export-response';
import { deactivateUser } from '../fn/operations/deactivate-user';
import { DeactivateUser$Params } from '../fn/operations/deactivate-user';
import { deleteLaborRole } from '../fn/operations/delete-labor-role';
import { DeleteLaborRole$Params } from '../fn/operations/delete-labor-role';
import { deleteServiceCatalogItem } from '../fn/operations/delete-service-catalog-item';
import { DeleteServiceCatalogItem$Params } from '../fn/operations/delete-service-catalog-item';
import { deleteUser } from '../fn/operations/delete-user';
import { DeleteUser$Params } from '../fn/operations/delete-user';
import { downloadAttachmentContent } from '../fn/operations/download-attachment-content';
import { DownloadAttachmentContent$Params } from '../fn/operations/download-attachment-content';
import { DuplicateCandidatesResponse } from '../models/duplicate-candidates-response';
import { exportLgpdDataSubject } from '../fn/operations/export-lgpd-data-subject';
import { ExportLgpdDataSubject$Params } from '../fn/operations/export-lgpd-data-subject';
import { getCompanyDuplicates } from '../fn/operations/get-company-duplicates';
import { GetCompanyDuplicates$Params } from '../fn/operations/get-company-duplicates';
import { getContactDuplicates } from '../fn/operations/get-contact-duplicates';
import { GetContactDuplicates$Params } from '../fn/operations/get-contact-duplicates';
import { getCrmMyWork } from '../fn/operations/get-crm-my-work';
import { GetCrmMyWork$Params } from '../fn/operations/get-crm-my-work';
import { getCrmOverview } from '../fn/operations/get-crm-overview';
import { GetCrmOverview$Params } from '../fn/operations/get-crm-overview';
import { getCrmWorkQueue } from '../fn/operations/get-crm-work-queue';
import { GetCrmWorkQueue$Params } from '../fn/operations/get-crm-work-queue';
import { getCurrentUser } from '../fn/operations/get-current-user';
import { GetCurrentUser$Params } from '../fn/operations/get-current-user';
import { getEstimateById } from '../fn/operations/get-estimate-by-id';
import { GetEstimateById$Params } from '../fn/operations/get-estimate-by-id';
import { getLeadDuplicates } from '../fn/operations/get-lead-duplicates';
import { GetLeadDuplicates$Params } from '../fn/operations/get-lead-duplicates';
import { getMyAgenda } from '../fn/operations/get-my-agenda';
import { GetMyAgenda$Params } from '../fn/operations/get-my-agenda';
import { getOpportunityBoard } from '../fn/operations/get-opportunity-board';
import { GetOpportunityBoard$Params } from '../fn/operations/get-opportunity-board';
import { getOpportunityStageHistory } from '../fn/operations/get-opportunity-stage-history';
import { GetOpportunityStageHistory$Params } from '../fn/operations/get-opportunity-stage-history';
import { getUserById } from '../fn/operations/get-user-by-id';
import { GetUserById$Params } from '../fn/operations/get-user-by-id';
import { globalSearch } from '../fn/operations/global-search';
import { GlobalSearch$Params } from '../fn/operations/global-search';
import { GlobalSearchResponseDto } from '../models/global-search-response-dto';
import { LeadAdminDetails } from '../models/lead-admin-details';
import { LeadCreateResponse } from '../models/lead-create-response';
import { LeadQualificationResponse } from '../models/lead-qualification-response';
import { LgpdAnonymizeResponse } from '../models/lgpd-anonymize-response';
import { LgpdRetentionPolicyDto } from '../models/lgpd-retention-policy-dto';
import { listAttachmentMetadata } from '../fn/operations/list-attachment-metadata';
import { ListAttachmentMetadata$Params } from '../fn/operations/list-attachment-metadata';
import { listLgpdRetentionPolicies } from '../fn/operations/list-lgpd-retention-policies';
import { ListLgpdRetentionPolicies$Params } from '../fn/operations/list-lgpd-retention-policies';
import { listNotes } from '../fn/operations/list-notes';
import { ListNotes$Params } from '../fn/operations/list-notes';
import { login } from '../fn/operations/login';
import { Login$Params } from '../fn/operations/login';
import { LoginResponse } from '../models/login-response';
import { logout } from '../fn/operations/logout';
import { Logout$Params } from '../fn/operations/logout';
import { mergeCompany } from '../fn/operations/merge-company';
import { MergeCompany$Params } from '../fn/operations/merge-company';
import { mergeContact } from '../fn/operations/merge-contact';
import { MergeContact$Params } from '../fn/operations/merge-contact';
import { mergeLead } from '../fn/operations/merge-lead';
import { MergeLead$Params } from '../fn/operations/merge-lead';
import { MergeResult } from '../models/merge-result';
import { moveOpportunityStage } from '../fn/operations/move-opportunity-stage';
import { MoveOpportunityStage$Params } from '../fn/operations/move-opportunity-stage';
import { MyAgendaResponse } from '../models/my-agenda-response';
import { NoteDto } from '../models/note-dto';
import { OpportunityBoardDto } from '../models/opportunity-board-dto';
import { OpportunityDto } from '../models/opportunity-dto';
import { OpportunityStageHistoryDto } from '../models/opportunity-stage-history-dto';
import { PagedAttachmentMetadata } from '../models/paged-attachment-metadata';
import { PagedLeadAdminList } from '../models/paged-lead-admin-list';
import { PagedNotes } from '../models/paged-notes';
import { PagedOpportunityList } from '../models/paged-opportunity-list';
import { PagedTimelineItems } from '../models/paged-timeline-items';
import { PagedUsers } from '../models/paged-users';
import { PipelineAnalyticsDto } from '../models/pipeline-analytics-dto';
import { refreshSession } from '../fn/operations/refresh-session';
import { RefreshSession$Params } from '../fn/operations/refresh-session';
import { reorderEstimateLines } from '../fn/operations/reorder-estimate-lines';
import { ReorderEstimateLines$Params } from '../fn/operations/reorder-estimate-lines';
import { requestAccess } from '../fn/operations/request-access';
import { RequestAccess$Params } from '../fn/operations/request-access';
import { requestEmailChange } from '../fn/operations/request-email-change';
import { RequestEmailChange$Params } from '../fn/operations/request-email-change';
import { requestPasswordReset } from '../fn/operations/request-password-reset';
import { RequestPasswordReset$Params } from '../fn/operations/request-password-reset';
import { resetPassword } from '../fn/operations/reset-password';
import { ResetPassword$Params } from '../fn/operations/reset-password';
import { resetUserPassword } from '../fn/operations/reset-user-password';
import { ResetUserPassword$Params } from '../fn/operations/reset-user-password';
import { searchEstimates } from '../fn/operations/search-estimates';
import { SearchEstimates$Params } from '../fn/operations/search-estimates';
import { searchTimeline } from '../fn/operations/search-timeline';
import { SearchTimeline$Params } from '../fn/operations/search-timeline';
import { searchUsers } from '../fn/operations/search-users';
import { SearchUsers$Params } from '../fn/operations/search-users';
import { updateEstimate } from '../fn/operations/update-estimate';
import { UpdateEstimate$Params } from '../fn/operations/update-estimate';
import { updateUser } from '../fn/operations/update-user';
import { UpdateUser$Params } from '../fn/operations/update-user';
import { uploadAttachment } from '../fn/operations/upload-attachment';
import { UploadAttachment$Params } from '../fn/operations/upload-attachment';
import { UserDto } from '../models/user-dto';
import { WorkQueueResponse } from '../models/work-queue-response';

@Injectable({ providedIn: 'root' })
export class ApiApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `login()` */
  static readonly LoginPath = '/api/v1/auth/login';

  /**
   * Login with email and password.
   *
   * Public endpoint. Returns a JWT access token for protected CRM endpoints.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `login()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  login$Response(params: Login$Params, context?: HttpContext): Observable<StrictHttpResponse<LoginResponse>> {
    const obs = login(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Login with email and password.
   *
   * Public endpoint. Returns a JWT access token for protected CRM endpoints.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `login$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  login(params: Login$Params, context?: HttpContext): Observable<LoginResponse> {
    const resp = this.login$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LoginResponse>): LoginResponse => r.body)
    );
  }

  /** Path part for operation `refreshSession()` */
  static readonly RefreshSessionPath = '/api/v1/auth/refresh';

  /**
   * Refresh authenticated session.
   *
   * Uses the HttpOnly refresh-token cookie and returns a new JWT access token.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `refreshSession()` instead.
   *
   * This method doesn't expect any request body.
   */
  refreshSession$Response(params?: RefreshSession$Params, context?: HttpContext): Observable<StrictHttpResponse<LoginResponse>> {
    const obs = refreshSession(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Refresh authenticated session.
   *
   * Uses the HttpOnly refresh-token cookie and returns a new JWT access token.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `refreshSession$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  refreshSession(params?: RefreshSession$Params, context?: HttpContext): Observable<LoginResponse> {
    const resp = this.refreshSession$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LoginResponse>): LoginResponse => r.body)
    );
  }

  /** Path part for operation `requestPasswordReset()` */
  static readonly RequestPasswordResetPath = '/api/v1/auth/forgot-password';

  /**
   * Request a password reset link.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `requestPasswordReset()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  requestPasswordReset$Response(params: RequestPasswordReset$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = requestPasswordReset(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Request a password reset link.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `requestPasswordReset$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  requestPasswordReset(params: RequestPasswordReset$Params, context?: HttpContext): Observable<void> {
    const resp = this.requestPasswordReset$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `resetPassword()` */
  static readonly ResetPasswordPath = '/api/v1/auth/reset-password';

  /**
   * Reset password using a temporary token.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `resetPassword()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  resetPassword$Response(params: ResetPassword$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = resetPassword(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reset password using a temporary token.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `resetPassword$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  resetPassword(params: ResetPassword$Params, context?: HttpContext): Observable<void> {
    const resp = this.resetPassword$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `requestEmailChange()` */
  static readonly RequestEmailChangePath = '/api/v1/auth/email-change-request';

  /**
   * Request an authenticated account email change.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `requestEmailChange()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  requestEmailChange$Response(params: RequestEmailChange$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = requestEmailChange(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Request an authenticated account email change.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `requestEmailChange$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  requestEmailChange(params: RequestEmailChange$Params, context?: HttpContext): Observable<void> {
    const resp = this.requestEmailChange$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `requestAccess()` */
  static readonly RequestAccessPath = '/api/v1/auth/request-access';

  /**
   * Request access to the CRM.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `requestAccess()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  requestAccess$Response(params: RequestAccess$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = requestAccess(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Request access to the CRM.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `requestAccess$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  requestAccess(params: RequestAccess$Params, context?: HttpContext): Observable<void> {
    const resp = this.requestAccess$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `logout()` */
  static readonly LogoutPath = '/api/v1/auth/logout';

  /**
   * Logout and revoke refresh token.
   *
   * Revokes the current refresh-token cookie when present and clears the cookie.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `logout()` instead.
   *
   * This method doesn't expect any request body.
   */
  logout$Response(params?: Logout$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = logout(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Logout and revoke refresh token.
   *
   * Revokes the current refresh-token cookie when present and clears the cookie.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `logout$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  logout(params?: Logout$Params, context?: HttpContext): Observable<void> {
    const resp = this.logout$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `getCurrentUser()` */
  static readonly GetCurrentUserPath = '/api/v1/auth/me';

  /**
   * Get current authenticated user.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCurrentUser()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCurrentUser$Response(params?: GetCurrentUser$Params, context?: HttpContext): Observable<StrictHttpResponse<AuthUserDto>> {
    const obs = getCurrentUser(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get current authenticated user.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCurrentUser$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCurrentUser(params?: GetCurrentUser$Params, context?: HttpContext): Observable<AuthUserDto> {
    const resp = this.getCurrentUser$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AuthUserDto>): AuthUserDto => r.body)
    );
  }

  /** Path part for operation `adminCheck()` */
  static readonly AdminCheckPath = '/api/v1/auth/admin-check';

  /**
   * Validate admin access.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `adminCheck()` instead.
   *
   * This method doesn't expect any request body.
   */
  adminCheck$Response(params?: AdminCheck$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = adminCheck(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Validate admin access.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `adminCheck$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  adminCheck(params?: AdminCheck$Params, context?: HttpContext): Observable<void> {
    const resp = this.adminCheck$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `getLeadDuplicates()` */
  static readonly GetLeadDuplicatesPath = '/api/v1/admin/leads/duplicates';

  /**
   * Find duplicate lead candidates.
   *
   * Returns explainable duplicate candidates for a lead using email, phone and normalized name/company.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getLeadDuplicates()` instead.
   *
   * This method doesn't expect any request body.
   */
  getLeadDuplicates$Response(params: GetLeadDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
    const obs = getLeadDuplicates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Find duplicate lead candidates.
   *
   * Returns explainable duplicate candidates for a lead using email, phone and normalized name/company.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getLeadDuplicates$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getLeadDuplicates(params: GetLeadDuplicates$Params, context?: HttpContext): Observable<DuplicateCandidatesResponse> {
    const resp = this.getLeadDuplicates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<DuplicateCandidatesResponse>): DuplicateCandidatesResponse => r.body)
    );
  }

  /** Path part for operation `searchUsers()` */
  static readonly SearchUsersPath = '/api/v1/users';

  /**
   * Search users.
   *
   * Admin-only endpoint to list CRM users with filters and pagination.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `searchUsers()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchUsers$Response(params?: SearchUsers$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedUsers>> {
    const obs = searchUsers(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search users.
   *
   * Admin-only endpoint to list CRM users with filters and pagination.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `searchUsers$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchUsers(params?: SearchUsers$Params, context?: HttpContext): Observable<PagedUsers> {
    const resp = this.searchUsers$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedUsers>): PagedUsers => r.body)
    );
  }

  /** Path part for operation `createUser()` */
  static readonly CreateUserPath = '/api/v1/users';

  /**
   * Create user.
   *
   * Admin-only endpoint to create a CRM user with an initial password and roles.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createUser()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createUser$Response(params: CreateUser$Params, context?: HttpContext): Observable<StrictHttpResponse<UserDto>> {
    const obs = createUser(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create user.
   *
   * Admin-only endpoint to create a CRM user with an initial password and roles.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createUser$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createUser(params: CreateUser$Params, context?: HttpContext): Observable<UserDto> {
    const resp = this.createUser$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<UserDto>): UserDto => r.body)
    );
  }

  /** Path part for operation `getUserById()` */
  static readonly GetUserByIdPath = '/api/v1/users/{id}';

  /**
   * Get user by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getUserById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getUserById$Response(params: GetUserById$Params, context?: HttpContext): Observable<StrictHttpResponse<UserDto>> {
    const obs = getUserById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get user by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getUserById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getUserById(params: GetUserById$Params, context?: HttpContext): Observable<UserDto> {
    const resp = this.getUserById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<UserDto>): UserDto => r.body)
    );
  }

  /** Path part for operation `updateUser()` */
  static readonly UpdateUserPath = '/api/v1/users/{id}';

  /**
   * Update user.
   *
   * Admin-only endpoint to update user profile and roles.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateUser()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateUser$Response(params: UpdateUser$Params, context?: HttpContext): Observable<StrictHttpResponse<UserDto>> {
    const obs = updateUser(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update user.
   *
   * Admin-only endpoint to update user profile and roles.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateUser$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateUser(params: UpdateUser$Params, context?: HttpContext): Observable<UserDto> {
    const resp = this.updateUser$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<UserDto>): UserDto => r.body)
    );
  }

  /** Path part for operation `deleteUser()` */
  static readonly DeleteUserPath = '/api/v1/users/{id}';

  /**
   * Delete user.
   *
   * Admin-only endpoint to permanently delete a non-admin user other than the current user.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteUser()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteUser$Response(params: DeleteUser$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteUser(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete user.
   *
   * Admin-only endpoint to permanently delete a non-admin user other than the current user.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteUser$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteUser(params: DeleteUser$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteUser$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `activateUser()` */
  static readonly ActivateUserPath = '/api/v1/users/{id}/activate';

  /**
   * Activate user.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `activateUser()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateUser$Response(params: ActivateUser$Params, context?: HttpContext): Observable<StrictHttpResponse<UserDto>> {
    const obs = activateUser(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Activate user.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `activateUser$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateUser(params: ActivateUser$Params, context?: HttpContext): Observable<UserDto> {
    const resp = this.activateUser$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<UserDto>): UserDto => r.body)
    );
  }

  /** Path part for operation `deactivateUser()` */
  static readonly DeactivateUserPath = '/api/v1/users/{id}/deactivate';

  /**
   * Deactivate user.
   *
   * Admin-only endpoint. The last active admin cannot be deactivated.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateUser()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateUser$Response(params: DeactivateUser$Params, context?: HttpContext): Observable<StrictHttpResponse<UserDto>> {
    const obs = deactivateUser(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate user.
   *
   * Admin-only endpoint. The last active admin cannot be deactivated.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateUser$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateUser(params: DeactivateUser$Params, context?: HttpContext): Observable<UserDto> {
    const resp = this.deactivateUser$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<UserDto>): UserDto => r.body)
    );
  }

  /** Path part for operation `resetUserPassword()` */
  static readonly ResetUserPasswordPath = '/api/v1/users/{id}/reset-password';

  /**
   * Reissue user access.
   *
   * Discards the current password, terminates active sessions and emails a single-use link for the user to set a new password. No password is sent or returned.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `resetUserPassword()` instead.
   *
   * This method doesn't expect any request body.
   */
  resetUserPassword$Response(params: ResetUserPassword$Params, context?: HttpContext): Observable<StrictHttpResponse<AccessInviteResultDto>> {
    const obs = resetUserPassword(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reissue user access.
   *
   * Discards the current password, terminates active sessions and emails a single-use link for the user to set a new password. No password is sent or returned.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `resetUserPassword$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  resetUserPassword(params: ResetUserPassword$Params, context?: HttpContext): Observable<AccessInviteResultDto> {
    const resp = this.resetUserPassword$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AccessInviteResultDto>): AccessInviteResultDto => r.body)
    );
  }

  /** Path part for operation `getCrmOverview()` */
  static readonly GetCrmOverviewPath = '/api/v1/crm/overview';

  /**
   * CRM operational overview.
   *
   * Consolidated CRM dashboard metrics for leads, opportunities, activities, estimates and proposals. Dates are UTC.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCrmOverview()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCrmOverview$Response(params?: GetCrmOverview$Params, context?: HttpContext): Observable<StrictHttpResponse<CrmOverviewDto>> {
    const obs = getCrmOverview(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * CRM operational overview.
   *
   * Consolidated CRM dashboard metrics for leads, opportunities, activities, estimates and proposals. Dates are UTC.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCrmOverview$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCrmOverview(params?: GetCrmOverview$Params, context?: HttpContext): Observable<CrmOverviewDto> {
    const resp = this.getCrmOverview$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CrmOverviewDto>): CrmOverviewDto => r.body)
    );
  }

  /** Path part for operation `getCrmMyWork()` */
  static readonly GetCrmMyWorkPath = '/api/v1/crm/my-work';

  /**
   * CRM authenticated user work summary.
   *
   * Operational summary for the authenticated user's assigned leads, opportunities, activities, estimates and proposals. Admin users may pass ownerId to inspect another owner.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCrmMyWork()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCrmMyWork$Response(params?: GetCrmMyWork$Params, context?: HttpContext): Observable<StrictHttpResponse<CrmMyWorkDto>> {
    const obs = getCrmMyWork(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * CRM authenticated user work summary.
   *
   * Operational summary for the authenticated user's assigned leads, opportunities, activities, estimates and proposals. Admin users may pass ownerId to inspect another owner.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCrmMyWork$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCrmMyWork(params?: GetCrmMyWork$Params, context?: HttpContext): Observable<CrmMyWorkDto> {
    const resp = this.getCrmMyWork$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CrmMyWorkDto>): CrmMyWorkDto => r.body)
    );
  }

  /** Path part for operation `getCrmWorkQueue()` */
  static readonly GetCrmWorkQueuePath = '/api/v1/crm/work-queue';

  /**
   * CRM prioritized work queue.
   *
   * Ranked operational queue answering "what needs my attention now". Complements `/crm/my-work` rather than replacing it: that one answers "how many", this one answers "which ones, and why". Each item carries the reason in plain language, the context it belongs to, and the front-end route that resolves it.
   *
   * There is deliberately no dismiss endpoint. An item leaves the queue when the activity is completed or cancelled, the lead is triaged, the opportunity moves stage or gains a next conversation, or the proposal is answered — never because someone hid it.
   *
   * The roles of the caller decide which sources are read at all; a source the permission matrix denies is never queried, not filtered out afterwards.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCrmWorkQueue()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCrmWorkQueue$Response(params?: GetCrmWorkQueue$Params, context?: HttpContext): Observable<StrictHttpResponse<WorkQueueResponse>> {
    const obs = getCrmWorkQueue(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * CRM prioritized work queue.
   *
   * Ranked operational queue answering "what needs my attention now". Complements `/crm/my-work` rather than replacing it: that one answers "how many", this one answers "which ones, and why". Each item carries the reason in plain language, the context it belongs to, and the front-end route that resolves it.
   *
   * There is deliberately no dismiss endpoint. An item leaves the queue when the activity is completed or cancelled, the lead is triaged, the opportunity moves stage or gains a next conversation, or the proposal is answered — never because someone hid it.
   *
   * The roles of the caller decide which sources are read at all; a source the permission matrix denies is never queried, not filtered out afterwards.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCrmWorkQueue$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCrmWorkQueue(params?: GetCrmWorkQueue$Params, context?: HttpContext): Observable<WorkQueueResponse> {
    const resp = this.getCrmWorkQueue$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<WorkQueueResponse>): WorkQueueResponse => r.body)
    );
  }

  /** Path part for operation `createLead()` */
  static readonly CreateLeadPath = '/api/v1/leads';

  /**
   * Create a new lead.
   *
   * Public endpoint. The server overwrites client.ip and client.userAgent with request metadata before persisting.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createLead()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createLead$Response(params: CreateLead$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadCreateResponse>> {
    const obs = createLead(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create a new lead.
   *
   * Public endpoint. The server overwrites client.ip and client.userAgent with request metadata before persisting.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createLead$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createLead(params: CreateLead$Params, context?: HttpContext): Observable<LeadCreateResponse> {
    const resp = this.createLead$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadCreateResponse>): LeadCreateResponse => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsGet()` */
  static readonly ApiV1AdminLeadsGetPath = '/api/v1/admin/leads';

  /**
   * Search admin leads.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1AdminLeadsGet$Response(params?: ApiV1AdminLeadsGet$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedLeadAdminList>> {
    const obs = apiV1AdminLeadsGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search admin leads.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1AdminLeadsGet(params?: ApiV1AdminLeadsGet$Params, context?: HttpContext): Observable<PagedLeadAdminList> {
    const resp = this.apiV1AdminLeadsGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedLeadAdminList>): PagedLeadAdminList => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsPost()` */
  static readonly ApiV1AdminLeadsPostPath = '/api/v1/admin/leads';

  /**
   * Create admin lead.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsPost$Response(params: ApiV1AdminLeadsPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
    const obs = apiV1AdminLeadsPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create admin lead.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsPost(params: ApiV1AdminLeadsPost$Params, context?: HttpContext): Observable<LeadAdminDetails> {
    const resp = this.apiV1AdminLeadsPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadAdminDetails>): LeadAdminDetails => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsIdGet()` */
  static readonly ApiV1AdminLeadsIdGetPath = '/api/v1/admin/leads/{id}';

  /**
   * Get admin lead by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1AdminLeadsIdGet$Response(params: ApiV1AdminLeadsIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
    const obs = apiV1AdminLeadsIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get admin lead by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1AdminLeadsIdGet(params: ApiV1AdminLeadsIdGet$Params, context?: HttpContext): Observable<LeadAdminDetails> {
    const resp = this.apiV1AdminLeadsIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadAdminDetails>): LeadAdminDetails => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsIdPut()` */
  static readonly ApiV1AdminLeadsIdPutPath = '/api/v1/admin/leads/{id}';

  /**
   * Update admin lead.
   *
   * Refused with 400 once the lead reaches a terminal status. The intake fields are the conversion's provenance: the company exists because *this* message arrived with *this* e-mail and *this* source. Fix customer data on the company or the contact, which exist for that and stay editable.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsIdPut$Response(params: ApiV1AdminLeadsIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
    const obs = apiV1AdminLeadsIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update admin lead.
   *
   * Refused with 400 once the lead reaches a terminal status. The intake fields are the conversion's provenance: the company exists because *this* message arrived with *this* e-mail and *this* source. Fix customer data on the company or the contact, which exist for that and stay editable.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsIdPut(params: ApiV1AdminLeadsIdPut$Params, context?: HttpContext): Observable<LeadAdminDetails> {
    const resp = this.apiV1AdminLeadsIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadAdminDetails>): LeadAdminDetails => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsIdDelete()` */
  static readonly ApiV1AdminLeadsIdDeletePath = '/api/v1/admin/leads/{id}';

  /**
   * Delete admin lead.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsIdDelete()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1AdminLeadsIdDelete$Response(params: ApiV1AdminLeadsIdDelete$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1AdminLeadsIdDelete(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete admin lead.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsIdDelete$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1AdminLeadsIdDelete(params: ApiV1AdminLeadsIdDelete$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1AdminLeadsIdDelete$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `mergeLead()` */
  static readonly MergeLeadPath = '/api/v1/admin/leads/{winnerId}/merge';

  /**
   * Merge duplicate lead into winner.
   *
   * Merges a loser lead into the winner, reassigns lead activities, soft-deletes the loser and audits the operation.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `mergeLead()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  mergeLead$Response(params: MergeLead$Params, context?: HttpContext): Observable<StrictHttpResponse<MergeResult>> {
    const obs = mergeLead(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Merge duplicate lead into winner.
   *
   * Merges a loser lead into the winner, reassigns lead activities, soft-deletes the loser and audits the operation.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `mergeLead$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  mergeLead(params: MergeLead$Params, context?: HttpContext): Observable<MergeResult> {
    const resp = this.mergeLead$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<MergeResult>): MergeResult => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsIdAssignOwnerPost()` */
  static readonly ApiV1AdminLeadsIdAssignOwnerPostPath = '/api/v1/admin/leads/{id}/assign-owner';

  /**
   * Assign lead owner.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsIdAssignOwnerPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsIdAssignOwnerPost$Response(params: ApiV1AdminLeadsIdAssignOwnerPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
    const obs = apiV1AdminLeadsIdAssignOwnerPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Assign lead owner.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsIdAssignOwnerPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsIdAssignOwnerPost(params: ApiV1AdminLeadsIdAssignOwnerPost$Params, context?: HttpContext): Observable<LeadAdminDetails> {
    const resp = this.apiV1AdminLeadsIdAssignOwnerPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadAdminDetails>): LeadAdminDetails => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsIdMarkProcessedPost()` */
  static readonly ApiV1AdminLeadsIdMarkProcessedPostPath = '/api/v1/admin/leads/{id}/mark-processed';

  /**
   * Mark lead processed.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsIdMarkProcessedPost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1AdminLeadsIdMarkProcessedPost$Response(params: ApiV1AdminLeadsIdMarkProcessedPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
    const obs = apiV1AdminLeadsIdMarkProcessedPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Mark lead processed.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsIdMarkProcessedPost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1AdminLeadsIdMarkProcessedPost(params: ApiV1AdminLeadsIdMarkProcessedPost$Params, context?: HttpContext): Observable<LeadAdminDetails> {
    const resp = this.apiV1AdminLeadsIdMarkProcessedPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadAdminDetails>): LeadAdminDetails => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsIdDiscardPost()` */
  static readonly ApiV1AdminLeadsIdDiscardPostPath = '/api/v1/admin/leads/{id}/discard';

  /**
   * Discard lead.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsIdDiscardPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsIdDiscardPost$Response(params: ApiV1AdminLeadsIdDiscardPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadAdminDetails>> {
    const obs = apiV1AdminLeadsIdDiscardPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Discard lead.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsIdDiscardPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsIdDiscardPost(params: ApiV1AdminLeadsIdDiscardPost$Params, context?: HttpContext): Observable<LeadAdminDetails> {
    const resp = this.apiV1AdminLeadsIdDiscardPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadAdminDetails>): LeadAdminDetails => r.body)
    );
  }

  /** Path part for operation `apiV1AdminLeadsIdQualifyPost()` */
  static readonly ApiV1AdminLeadsIdQualifyPostPath = '/api/v1/admin/leads/{id}/qualify';

  /**
   * Qualify lead and convert to company, contact and opportunity.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1AdminLeadsIdQualifyPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsIdQualifyPost$Response(params: ApiV1AdminLeadsIdQualifyPost$Params, context?: HttpContext): Observable<StrictHttpResponse<LeadQualificationResponse>> {
    const obs = apiV1AdminLeadsIdQualifyPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Qualify lead and convert to company, contact and opportunity.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1AdminLeadsIdQualifyPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1AdminLeadsIdQualifyPost(params: ApiV1AdminLeadsIdQualifyPost$Params, context?: HttpContext): Observable<LeadQualificationResponse> {
    const resp = this.apiV1AdminLeadsIdQualifyPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LeadQualificationResponse>): LeadQualificationResponse => r.body)
    );
  }

  /** Path part for operation `apiV1CompaniesGet()` */
  static readonly ApiV1CompaniesGetPath = '/api/v1/companies';

  /**
   * Search companies.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1CompaniesGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesGet$Response(params?: ApiV1CompaniesGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1CompaniesGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search companies.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1CompaniesGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesGet(params?: ApiV1CompaniesGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1CompaniesGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1CompaniesPost()` */
  static readonly ApiV1CompaniesPostPath = '/api/v1/companies';

  /**
   * Create company.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1CompaniesPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1CompaniesPost$Response(params: ApiV1CompaniesPost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1CompaniesPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create company.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1CompaniesPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1CompaniesPost(params: ApiV1CompaniesPost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1CompaniesPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `getCompanyDuplicates()` */
  static readonly GetCompanyDuplicatesPath = '/api/v1/companies/duplicates';

  /**
   * Find duplicate company candidates.
   *
   * Returns explainable duplicate candidates for a company using CNPJ, normalized name and normalized trade name.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCompanyDuplicates()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCompanyDuplicates$Response(params: GetCompanyDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
    const obs = getCompanyDuplicates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Find duplicate company candidates.
   *
   * Returns explainable duplicate candidates for a company using CNPJ, normalized name and normalized trade name.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCompanyDuplicates$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCompanyDuplicates(params: GetCompanyDuplicates$Params, context?: HttpContext): Observable<DuplicateCandidatesResponse> {
    const resp = this.getCompanyDuplicates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<DuplicateCandidatesResponse>): DuplicateCandidatesResponse => r.body)
    );
  }

  /** Path part for operation `apiV1CompaniesIdGet()` */
  static readonly ApiV1CompaniesIdGetPath = '/api/v1/companies/{id}';

  /**
   * Get company by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1CompaniesIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesIdGet$Response(params: ApiV1CompaniesIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1CompaniesIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get company by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1CompaniesIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesIdGet(params: ApiV1CompaniesIdGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1CompaniesIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1CompaniesIdPut()` */
  static readonly ApiV1CompaniesIdPutPath = '/api/v1/companies/{id}';

  /**
   * Update company.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1CompaniesIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1CompaniesIdPut$Response(params: ApiV1CompaniesIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1CompaniesIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update company.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1CompaniesIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1CompaniesIdPut(params: ApiV1CompaniesIdPut$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1CompaniesIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `mergeCompany()` */
  static readonly MergeCompanyPath = '/api/v1/companies/{winnerId}/merge';

  /**
   * Merge duplicate company into winner.
   *
   * Reassigns contacts, opportunities and activities to the winner company, soft-deletes the loser and audits the operation.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `mergeCompany()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  mergeCompany$Response(params: MergeCompany$Params, context?: HttpContext): Observable<StrictHttpResponse<MergeResult>> {
    const obs = mergeCompany(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Merge duplicate company into winner.
   *
   * Reassigns contacts, opportunities and activities to the winner company, soft-deletes the loser and audits the operation.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `mergeCompany$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  mergeCompany(params: MergeCompany$Params, context?: HttpContext): Observable<MergeResult> {
    const resp = this.mergeCompany$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<MergeResult>): MergeResult => r.body)
    );
  }

  /** Path part for operation `apiV1CompaniesIdArchivePost()` */
  static readonly ApiV1CompaniesIdArchivePostPath = '/api/v1/companies/{id}/archive';

  /**
   * Archive company.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1CompaniesIdArchivePost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesIdArchivePost$Response(params: ApiV1CompaniesIdArchivePost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1CompaniesIdArchivePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Archive company.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1CompaniesIdArchivePost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesIdArchivePost(params: ApiV1CompaniesIdArchivePost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1CompaniesIdArchivePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1CompaniesIdUnarchivePost()` */
  static readonly ApiV1CompaniesIdUnarchivePostPath = '/api/v1/companies/{id}/unarchive';

  /**
   * Unarchive company.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1CompaniesIdUnarchivePost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesIdUnarchivePost$Response(params: ApiV1CompaniesIdUnarchivePost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1CompaniesIdUnarchivePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Unarchive company.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1CompaniesIdUnarchivePost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesIdUnarchivePost(params: ApiV1CompaniesIdUnarchivePost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1CompaniesIdUnarchivePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ContactsGet()` */
  static readonly ApiV1ContactsGetPath = '/api/v1/contacts';

  /**
   * Search contacts.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ContactsGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ContactsGet$Response(params?: ApiV1ContactsGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ContactsGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search contacts.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ContactsGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ContactsGet(params?: ApiV1ContactsGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ContactsGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ContactsPost()` */
  static readonly ApiV1ContactsPostPath = '/api/v1/contacts';

  /**
   * Create contact.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ContactsPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ContactsPost$Response(params: ApiV1ContactsPost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ContactsPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create contact.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ContactsPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ContactsPost(params: ApiV1ContactsPost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ContactsPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `getContactDuplicates()` */
  static readonly GetContactDuplicatesPath = '/api/v1/contacts/duplicates';

  /**
   * Find duplicate contact candidates.
   *
   * Returns explainable duplicate candidates for a contact within the same company using email, phone, WhatsApp and normalized name.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getContactDuplicates()` instead.
   *
   * This method doesn't expect any request body.
   */
  getContactDuplicates$Response(params: GetContactDuplicates$Params, context?: HttpContext): Observable<StrictHttpResponse<DuplicateCandidatesResponse>> {
    const obs = getContactDuplicates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Find duplicate contact candidates.
   *
   * Returns explainable duplicate candidates for a contact within the same company using email, phone, WhatsApp and normalized name.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getContactDuplicates$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getContactDuplicates(params: GetContactDuplicates$Params, context?: HttpContext): Observable<DuplicateCandidatesResponse> {
    const resp = this.getContactDuplicates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<DuplicateCandidatesResponse>): DuplicateCandidatesResponse => r.body)
    );
  }

  /** Path part for operation `apiV1ContactsIdGet()` */
  static readonly ApiV1ContactsIdGetPath = '/api/v1/contacts/{id}';

  /**
   * Get contact by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ContactsIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ContactsIdGet$Response(params: ApiV1ContactsIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ContactsIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get contact by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ContactsIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ContactsIdGet(params: ApiV1ContactsIdGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ContactsIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ContactsIdPut()` */
  static readonly ApiV1ContactsIdPutPath = '/api/v1/contacts/{id}';

  /**
   * Update contact.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ContactsIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ContactsIdPut$Response(params: ApiV1ContactsIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ContactsIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update contact.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ContactsIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ContactsIdPut(params: ApiV1ContactsIdPut$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ContactsIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ContactsIdDelete()` */
  static readonly ApiV1ContactsIdDeletePath = '/api/v1/contacts/{id}';

  /**
   * Delete contact.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ContactsIdDelete()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ContactsIdDelete$Response(params: ApiV1ContactsIdDelete$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ContactsIdDelete(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete contact.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ContactsIdDelete$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ContactsIdDelete(params: ApiV1ContactsIdDelete$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ContactsIdDelete$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `mergeContact()` */
  static readonly MergeContactPath = '/api/v1/contacts/{winnerId}/merge';

  /**
   * Merge duplicate contact into winner.
   *
   * Reassigns activities and opportunity primary-contact links to the winner contact, soft-deletes the loser and audits the operation.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `mergeContact()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  mergeContact$Response(params: MergeContact$Params, context?: HttpContext): Observable<StrictHttpResponse<MergeResult>> {
    const obs = mergeContact(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Merge duplicate contact into winner.
   *
   * Reassigns activities and opportunity primary-contact links to the winner contact, soft-deletes the loser and audits the operation.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `mergeContact$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  mergeContact(params: MergeContact$Params, context?: HttpContext): Observable<MergeResult> {
    const resp = this.mergeContact$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<MergeResult>): MergeResult => r.body)
    );
  }

  /** Path part for operation `apiV1CompaniesCompanyIdContactsGet()` */
  static readonly ApiV1CompaniesCompanyIdContactsGetPath = '/api/v1/companies/{companyId}/contacts';

  /**
   * List contacts by company.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1CompaniesCompanyIdContactsGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesCompanyIdContactsGet$Response(params: ApiV1CompaniesCompanyIdContactsGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1CompaniesCompanyIdContactsGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List contacts by company.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1CompaniesCompanyIdContactsGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1CompaniesCompanyIdContactsGet(params: ApiV1CompaniesCompanyIdContactsGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1CompaniesCompanyIdContactsGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1OpportunitiesGet()` */
  static readonly ApiV1OpportunitiesGetPath = '/api/v1/opportunities';

  /**
   * Search opportunities.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1OpportunitiesGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1OpportunitiesGet$Response(params?: ApiV1OpportunitiesGet$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedOpportunityList>> {
    const obs = apiV1OpportunitiesGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search opportunities.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1OpportunitiesGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1OpportunitiesGet(params?: ApiV1OpportunitiesGet$Params, context?: HttpContext): Observable<PagedOpportunityList> {
    const resp = this.apiV1OpportunitiesGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedOpportunityList>): PagedOpportunityList => r.body)
    );
  }

  /** Path part for operation `apiV1OpportunitiesPost()` */
  static readonly ApiV1OpportunitiesPostPath = '/api/v1/opportunities';

  /**
   * Create opportunity.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1OpportunitiesPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1OpportunitiesPost$Response(params: ApiV1OpportunitiesPost$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
    const obs = apiV1OpportunitiesPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create opportunity.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1OpportunitiesPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1OpportunitiesPost(params: ApiV1OpportunitiesPost$Params, context?: HttpContext): Observable<OpportunityDto> {
    const resp = this.apiV1OpportunitiesPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityDto>): OpportunityDto => r.body)
    );
  }

  /** Path part for operation `getOpportunityBoard()` */
  static readonly GetOpportunityBoardPath = '/api/v1/opportunities/board';

  /**
   * Get opportunity pipeline board.
   *
   * Open opportunities grouped by stage, filtered and measured on the server. The board used to return every open deal so the frontend could filter owner, category and date in memory and compute weighted value and average ticket on the client — which does not scale and, worse, produced numbers that could disagree with the official ones.
   * Each column returns at most `columnLimit` cards, while the metrics cover the whole filtered set: the column says how many deals exist even when it shows twenty. MRR, ARR and TCV come from the official commercial-terms calculator, not from a second formula written in SQL.
   * Authorisation is applied before aggregation: a user whose read scope only reaches their own portfolio never receives a total that sums everyone else's — the number would leak what the list hides.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getOpportunityBoard()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityBoard$Response(params?: GetOpportunityBoard$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityBoardDto>> {
    const obs = getOpportunityBoard(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get opportunity pipeline board.
   *
   * Open opportunities grouped by stage, filtered and measured on the server. The board used to return every open deal so the frontend could filter owner, category and date in memory and compute weighted value and average ticket on the client — which does not scale and, worse, produced numbers that could disagree with the official ones.
   * Each column returns at most `columnLimit` cards, while the metrics cover the whole filtered set: the column says how many deals exist even when it shows twenty. MRR, ARR and TCV come from the official commercial-terms calculator, not from a second formula written in SQL.
   * Authorisation is applied before aggregation: a user whose read scope only reaches their own portfolio never receives a total that sums everyone else's — the number would leak what the list hides.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getOpportunityBoard$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityBoard(params?: GetOpportunityBoard$Params, context?: HttpContext): Observable<OpportunityBoardDto> {
    const resp = this.getOpportunityBoard$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityBoardDto>): OpportunityBoardDto => r.body)
    );
  }

  /** Path part for operation `apiV1OpportunitiesIdGet()` */
  static readonly ApiV1OpportunitiesIdGetPath = '/api/v1/opportunities/{id}';

  /**
   * Get opportunity by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1OpportunitiesIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1OpportunitiesIdGet$Response(params: ApiV1OpportunitiesIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
    const obs = apiV1OpportunitiesIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get opportunity by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1OpportunitiesIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1OpportunitiesIdGet(params: ApiV1OpportunitiesIdGet$Params, context?: HttpContext): Observable<OpportunityDto> {
    const resp = this.apiV1OpportunitiesIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityDto>): OpportunityDto => r.body)
    );
  }

  /** Path part for operation `apiV1OpportunitiesIdPut()` */
  static readonly ApiV1OpportunitiesIdPutPath = '/api/v1/opportunities/{id}';

  /**
   * Update opportunity.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1OpportunitiesIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1OpportunitiesIdPut$Response(params: ApiV1OpportunitiesIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
    const obs = apiV1OpportunitiesIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update opportunity.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1OpportunitiesIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1OpportunitiesIdPut(params: ApiV1OpportunitiesIdPut$Params, context?: HttpContext): Observable<OpportunityDto> {
    const resp = this.apiV1OpportunitiesIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityDto>): OpportunityDto => r.body)
    );
  }

  /** Path part for operation `getOpportunityStageHistory()` */
  static readonly GetOpportunityStageHistoryPath = '/api/v1/opportunities/{id}/stage-history';

  /**
   * Get opportunity stage history.
   *
   * Returns stage transitions ordered by most recent first.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getOpportunityStageHistory()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityStageHistory$Response(params: GetOpportunityStageHistory$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<OpportunityStageHistoryDto>>> {
    const obs = getOpportunityStageHistory(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get opportunity stage history.
   *
   * Returns stage transitions ordered by most recent first.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getOpportunityStageHistory$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getOpportunityStageHistory(params: GetOpportunityStageHistory$Params, context?: HttpContext): Observable<Array<OpportunityStageHistoryDto>> {
    const resp = this.getOpportunityStageHistory$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<OpportunityStageHistoryDto>>): Array<OpportunityStageHistoryDto> => r.body)
    );
  }

  /** Path part for operation `moveOpportunityStage()` */
  static readonly MoveOpportunityStagePath = '/api/v1/opportunities/{id}/move-stage';

  /**
   * Move opportunity stage.
   *
   * Moves an open opportunity to another active stage, records stage history and writes AuditLog.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `moveOpportunityStage()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  moveOpportunityStage$Response(params: MoveOpportunityStage$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
    const obs = moveOpportunityStage(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Move opportunity stage.
   *
   * Moves an open opportunity to another active stage, records stage history and writes AuditLog.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `moveOpportunityStage$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  moveOpportunityStage(params: MoveOpportunityStage$Params, context?: HttpContext): Observable<OpportunityDto> {
    const resp = this.moveOpportunityStage$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityDto>): OpportunityDto => r.body)
    );
  }

  /** Path part for operation `apiV1OpportunitiesIdMarkWonPost()` */
  static readonly ApiV1OpportunitiesIdMarkWonPostPath = '/api/v1/opportunities/{id}/mark-won';

  /**
   * Mark opportunity as won.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1OpportunitiesIdMarkWonPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1OpportunitiesIdMarkWonPost$Response(params: ApiV1OpportunitiesIdMarkWonPost$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
    const obs = apiV1OpportunitiesIdMarkWonPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Mark opportunity as won.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1OpportunitiesIdMarkWonPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1OpportunitiesIdMarkWonPost(params: ApiV1OpportunitiesIdMarkWonPost$Params, context?: HttpContext): Observable<OpportunityDto> {
    const resp = this.apiV1OpportunitiesIdMarkWonPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityDto>): OpportunityDto => r.body)
    );
  }

  /** Path part for operation `apiV1OpportunitiesIdMarkLostPost()` */
  static readonly ApiV1OpportunitiesIdMarkLostPostPath = '/api/v1/opportunities/{id}/mark-lost';

  /**
   * Mark opportunity as lost.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1OpportunitiesIdMarkLostPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1OpportunitiesIdMarkLostPost$Response(params: ApiV1OpportunitiesIdMarkLostPost$Params, context?: HttpContext): Observable<StrictHttpResponse<OpportunityDto>> {
    const obs = apiV1OpportunitiesIdMarkLostPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Mark opportunity as lost.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1OpportunitiesIdMarkLostPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1OpportunitiesIdMarkLostPost(params: ApiV1OpportunitiesIdMarkLostPost$Params, context?: HttpContext): Observable<OpportunityDto> {
    const resp = this.apiV1OpportunitiesIdMarkLostPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<OpportunityDto>): OpportunityDto => r.body)
    );
  }

  /** Path part for operation `searchEstimates()` */
  static readonly SearchEstimatesPath = '/api/v1/estimates';

  /**
   * Search estimates.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `searchEstimates()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchEstimates$Response(params?: SearchEstimates$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = searchEstimates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search estimates.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `searchEstimates$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchEstimates(params?: SearchEstimates$Params, context?: HttpContext): Observable<void> {
    const resp = this.searchEstimates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `getEstimateById()` */
  static readonly GetEstimateByIdPath = '/api/v1/estimates/{id}';

  /**
   * Get estimate by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getEstimateById()` instead.
   *
   * This method doesn't expect any request body.
   */
  getEstimateById$Response(params: GetEstimateById$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = getEstimateById(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get estimate by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getEstimateById$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getEstimateById(params: GetEstimateById$Params, context?: HttpContext): Observable<void> {
    const resp = this.getEstimateById$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `updateEstimate()` */
  static readonly UpdateEstimatePath = '/api/v1/estimates/{id}';

  /**
   * Update draft estimate.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateEstimate()` instead.
   *
   * This method doesn't expect any request body.
   */
  updateEstimate$Response(params: UpdateEstimate$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = updateEstimate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update draft estimate.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateEstimate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  updateEstimate(params: UpdateEstimate$Params, context?: HttpContext): Observable<void> {
    const resp = this.updateEstimate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `approveEstimate()` */
  static readonly ApproveEstimatePath = '/api/v1/estimates/{id}/approve';

  /**
   * Approve estimate.
   *
   * Freezes the estimate: from here on it explains the price of a proposal that left the company, and neither its lines nor its totals change again.
   *
   * `rowVersion` is optional and checked when sent. Approving is a decision made looking at numbers, so a draft edited after the screen loaded would freeze a value the approver never saw. Requiring the field is a Contract step, pending the Web client sending it.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `approveEstimate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  approveEstimate$Response(params: ApproveEstimate$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = approveEstimate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Approve estimate.
   *
   * Freezes the estimate: from here on it explains the price of a proposal that left the company, and neither its lines nor its totals change again.
   *
   * `rowVersion` is optional and checked when sent. Approving is a decision made looking at numbers, so a draft edited after the screen loaded would freeze a value the approver never saw. Requiring the field is a Contract step, pending the Web client sending it.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `approveEstimate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  approveEstimate(params: ApproveEstimate$Params, context?: HttpContext): Observable<void> {
    const resp = this.approveEstimate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `reorderEstimateLines()` */
  static readonly ReorderEstimateLinesPath = '/api/v1/estimates/{id}/lines/order';

  /**
   * Reorder estimate composition lines.
   *
   * Reordering does not change price, hours or content — it is the same composition read in a different sequence — so it is its own operation instead of a full document `PUT` that would resend and recompute everything it does not touch.
   *
   * `lineIds` is the complete sequence of the estimate's lines: a partial list would leave the missing ones at their old position and create ties. `rowVersion` is required here, unlike on approve, because order is exactly the kind of change the next save erases without a trace — two people dragging lines at the same time would silently lose the first one's work.
   *
   * Draft only: order is part of the document the client received.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `reorderEstimateLines()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  reorderEstimateLines$Response(params: ReorderEstimateLines$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = reorderEstimateLines(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reorder estimate composition lines.
   *
   * Reordering does not change price, hours or content — it is the same composition read in a different sequence — so it is its own operation instead of a full document `PUT` that would resend and recompute everything it does not touch.
   *
   * `lineIds` is the complete sequence of the estimate's lines: a partial list would leave the missing ones at their old position and create ties. `rowVersion` is required here, unlike on approve, because order is exactly the kind of change the next save erases without a trace — two people dragging lines at the same time would silently lose the first one's work.
   *
   * Draft only: order is part of the document the client received.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `reorderEstimateLines$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  reorderEstimateLines(params: ReorderEstimateLines$Params, context?: HttpContext): Observable<void> {
    const resp = this.reorderEstimateLines$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `cloneEstimate()` */
  static readonly CloneEstimatePath = '/api/v1/estimates/{id}/clone';

  /**
   * Clone estimate as draft.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `cloneEstimate()` instead.
   *
   * This method doesn't expect any request body.
   */
  cloneEstimate$Response(params: CloneEstimate$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = cloneEstimate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Clone estimate as draft.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `cloneEstimate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  cloneEstimate(params: CloneEstimate$Params, context?: HttpContext): Observable<void> {
    const resp = this.cloneEstimate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `createEstimate()` */
  static readonly CreateEstimatePath = '/api/v1/opportunities/{opportunityId}/estimates';

  /**
   * Create estimate for opportunity.
   *
   * Uses commercial pricing formula finalPrice = grossPrice - discountAmount + adjustmentAmount. Defaults keep old behavior.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createEstimate()` instead.
   *
   * This method doesn't expect any request body.
   */
  createEstimate$Response(params: CreateEstimate$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = createEstimate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create estimate for opportunity.
   *
   * Uses commercial pricing formula finalPrice = grossPrice - discountAmount + adjustmentAmount. Defaults keep old behavior.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createEstimate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  createEstimate(params: CreateEstimate$Params, context?: HttpContext): Observable<void> {
    const resp = this.createEstimate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ActivitiesGet()` */
  static readonly ApiV1ActivitiesGetPath = '/api/v1/activities';

  /**
   * Search activities.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ActivitiesGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ActivitiesGet$Response(params?: ApiV1ActivitiesGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ActivitiesGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search activities.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ActivitiesGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ActivitiesGet(params?: ApiV1ActivitiesGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ActivitiesGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ActivitiesPost()` */
  static readonly ApiV1ActivitiesPostPath = '/api/v1/activities';

  /**
   * Create activity.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ActivitiesPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ActivitiesPost$Response(params: ApiV1ActivitiesPost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ActivitiesPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create activity.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ActivitiesPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ActivitiesPost(params: ApiV1ActivitiesPost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ActivitiesPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `getMyAgenda()` */
  static readonly GetMyAgendaPath = '/api/v1/activities/my-agenda';

  /**
   * Get activity agenda.
   *
   * Returns the authenticated user's activities. Admin users may inspect one owner or the full operation. Day boundaries follow the requested IANA time zone.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getMyAgenda()` instead.
   *
   * This method doesn't expect any request body.
   */
  getMyAgenda$Response(params?: GetMyAgenda$Params, context?: HttpContext): Observable<StrictHttpResponse<MyAgendaResponse>> {
    const obs = getMyAgenda(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get activity agenda.
   *
   * Returns the authenticated user's activities. Admin users may inspect one owner or the full operation. Day boundaries follow the requested IANA time zone.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getMyAgenda$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getMyAgenda(params?: GetMyAgenda$Params, context?: HttpContext): Observable<MyAgendaResponse> {
    const resp = this.getMyAgenda$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<MyAgendaResponse>): MyAgendaResponse => r.body)
    );
  }

  /** Path part for operation `searchTimeline()` */
  static readonly SearchTimelinePath = '/api/v1/timeline';

  /**
   * Search the commercial timeline.
   *
   * The commercial history of a CRM record: what happened, in the words the team uses. Read from stored timeline events, not derived from the audit log — audit answers "who changed what, before and after", for investigation. Dates are UTC and results are ordered by occurredAt descending.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `searchTimeline()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchTimeline$Response(params: SearchTimeline$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedTimelineItems>> {
    const obs = searchTimeline(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search the commercial timeline.
   *
   * The commercial history of a CRM record: what happened, in the words the team uses. Read from stored timeline events, not derived from the audit log — audit answers "who changed what, before and after", for investigation. Dates are UTC and results are ordered by occurredAt descending.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `searchTimeline$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  searchTimeline(params: SearchTimeline$Params, context?: HttpContext): Observable<PagedTimelineItems> {
    const resp = this.searchTimeline$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedTimelineItems>): PagedTimelineItems => r.body)
    );
  }

  /** Path part for operation `listNotes()` */
  static readonly ListNotesPath = '/api/v1/notes';

  /**
   * List internal notes by entity.
   *
   * Returns internal commercial notes linked to a supported CRM entity. Results are ordered by createdAt descending.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listNotes()` instead.
   *
   * This method doesn't expect any request body.
   */
  listNotes$Response(params: ListNotes$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedNotes>> {
    const obs = listNotes(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List internal notes by entity.
   *
   * Returns internal commercial notes linked to a supported CRM entity. Results are ordered by createdAt descending.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listNotes$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listNotes(params: ListNotes$Params, context?: HttpContext): Observable<PagedNotes> {
    const resp = this.listNotes$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedNotes>): PagedNotes => r.body)
    );
  }

  /** Path part for operation `createNote()` */
  static readonly CreateNotePath = '/api/v1/notes';

  /**
   * Create internal note.
   *
   * Creates an internal note linked to a supported CRM entity. This does not expose public content and writes an operational audit event for timeline composition.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createNote()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createNote$Response(params: CreateNote$Params, context?: HttpContext): Observable<StrictHttpResponse<NoteDto>> {
    const obs = createNote(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create internal note.
   *
   * Creates an internal note linked to a supported CRM entity. This does not expose public content and writes an operational audit event for timeline composition.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createNote$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createNote(params: CreateNote$Params, context?: HttpContext): Observable<NoteDto> {
    const resp = this.createNote$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<NoteDto>): NoteDto => r.body)
    );
  }

  /** Path part for operation `listAttachmentMetadata()` */
  static readonly ListAttachmentMetadataPath = '/api/v1/attachments';

  /**
   * List attachment metadata by entity.
   *
   * Returns commercial attachment metadata linked to a supported CRM entity. This endpoint does not serve binary files.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listAttachmentMetadata()` instead.
   *
   * This method doesn't expect any request body.
   */
  listAttachmentMetadata$Response(params: ListAttachmentMetadata$Params, context?: HttpContext): Observable<StrictHttpResponse<PagedAttachmentMetadata>> {
    const obs = listAttachmentMetadata(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List attachment metadata by entity.
   *
   * Returns commercial attachment metadata linked to a supported CRM entity. This endpoint does not serve binary files.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listAttachmentMetadata$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listAttachmentMetadata(params: ListAttachmentMetadata$Params, context?: HttpContext): Observable<PagedAttachmentMetadata> {
    const resp = this.listAttachmentMetadata$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PagedAttachmentMetadata>): PagedAttachmentMetadata => r.body)
    );
  }

  /** Path part for operation `createAttachmentMetadata()` */
  static readonly CreateAttachmentMetadataPath = '/api/v1/attachments/metadata';

  /**
   * Create attachment metadata.
   *
   * Registers metadata for a commercial attachment without uploading or storing binary content.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createAttachmentMetadata()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createAttachmentMetadata$Response(params: CreateAttachmentMetadata$Params, context?: HttpContext): Observable<StrictHttpResponse<AttachmentMetadataDto>> {
    const obs = createAttachmentMetadata(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create attachment metadata.
   *
   * Registers metadata for a commercial attachment without uploading or storing binary content.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createAttachmentMetadata$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createAttachmentMetadata(params: CreateAttachmentMetadata$Params, context?: HttpContext): Observable<AttachmentMetadataDto> {
    const resp = this.createAttachmentMetadata$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AttachmentMetadataDto>): AttachmentMetadataDto => r.body)
    );
  }

  /** Path part for operation `uploadAttachment()` */
  static readonly UploadAttachmentPath = '/api/v1/attachments/upload';

  /**
   * Upload commercial attachment.
   *
   * Stores a binary file and registers attachment metadata linked to a supported CRM entity.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `uploadAttachment()` instead.
   *
   * This method sends `multipart/form-data` and handles request body of type `multipart/form-data`.
   */
  uploadAttachment$Response(params: UploadAttachment$Params, context?: HttpContext): Observable<StrictHttpResponse<AttachmentMetadataDto>> {
    const obs = uploadAttachment(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Upload commercial attachment.
   *
   * Stores a binary file and registers attachment metadata linked to a supported CRM entity.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `uploadAttachment$Response()` instead.
   *
   * This method sends `multipart/form-data` and handles request body of type `multipart/form-data`.
   */
  uploadAttachment(params: UploadAttachment$Params, context?: HttpContext): Observable<AttachmentMetadataDto> {
    const resp = this.uploadAttachment$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AttachmentMetadataDto>): AttachmentMetadataDto => r.body)
    );
  }

  /** Path part for operation `downloadAttachmentContent()` */
  static readonly DownloadAttachmentContentPath = '/api/v1/attachments/{id}/content';

  /**
   * Download attachment content.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `downloadAttachmentContent()` instead.
   *
   * This method doesn't expect any request body.
   */
  downloadAttachmentContent$Response(params: DownloadAttachmentContent$Params, context?: HttpContext): Observable<StrictHttpResponse<Blob>> {
    const obs = downloadAttachmentContent(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Download attachment content.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `downloadAttachmentContent$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  downloadAttachmentContent(params: DownloadAttachmentContent$Params, context?: HttpContext): Observable<Blob> {
    const resp = this.downloadAttachmentContent$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Blob>): Blob => r.body)
    );
  }

  /** Path part for operation `exportLgpdDataSubject()` */
  static readonly ExportLgpdDataSubjectPath = '/api/v1/lgpd/data-subjects/export';

  /**
   * Export data subject information by email.
   *
   * Admin-only LGPD endpoint. Returns a consolidated JSON view of structured personal data found for the searched email without generating files.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `exportLgpdDataSubject()` instead.
   *
   * This method doesn't expect any request body.
   */
  exportLgpdDataSubject$Response(params: ExportLgpdDataSubject$Params, context?: HttpContext): Observable<StrictHttpResponse<DataSubjectExportResponse>> {
    const obs = exportLgpdDataSubject(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Export data subject information by email.
   *
   * Admin-only LGPD endpoint. Returns a consolidated JSON view of structured personal data found for the searched email without generating files.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `exportLgpdDataSubject$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  exportLgpdDataSubject(params: ExportLgpdDataSubject$Params, context?: HttpContext): Observable<DataSubjectExportResponse> {
    const resp = this.exportLgpdDataSubject$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<DataSubjectExportResponse>): DataSubjectExportResponse => r.body)
    );
  }

  /** Path part for operation `anonymizeLgpdDataSubject()` */
  static readonly AnonymizeLgpdDataSubjectPath = '/api/v1/lgpd/anonymize';

  /**
   * Anonymize structured personal data by email.
   *
   * Admin-only LGPD endpoint. Masks structured personal fields while preserving CRM relationships and auditability.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `anonymizeLgpdDataSubject()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  anonymizeLgpdDataSubject$Response(params: AnonymizeLgpdDataSubject$Params, context?: HttpContext): Observable<StrictHttpResponse<LgpdAnonymizeResponse>> {
    const obs = anonymizeLgpdDataSubject(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Anonymize structured personal data by email.
   *
   * Admin-only LGPD endpoint. Masks structured personal fields while preserving CRM relationships and auditability.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `anonymizeLgpdDataSubject$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  anonymizeLgpdDataSubject(params: AnonymizeLgpdDataSubject$Params, context?: HttpContext): Observable<LgpdAnonymizeResponse> {
    const resp = this.anonymizeLgpdDataSubject$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<LgpdAnonymizeResponse>): LgpdAnonymizeResponse => r.body)
    );
  }

  /** Path part for operation `listLgpdRetentionPolicies()` */
  static readonly ListLgpdRetentionPoliciesPath = '/api/v1/lgpd/retention-policies';

  /**
   * List effective LGPD retention policies.
   *
   * Admin-only endpoint returning the effective retention/anonymization policy values configured for structured personal data.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listLgpdRetentionPolicies()` instead.
   *
   * This method doesn't expect any request body.
   */
  listLgpdRetentionPolicies$Response(params?: ListLgpdRetentionPolicies$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<LgpdRetentionPolicyDto>>> {
    const obs = listLgpdRetentionPolicies(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List effective LGPD retention policies.
   *
   * Admin-only endpoint returning the effective retention/anonymization policy values configured for structured personal data.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listLgpdRetentionPolicies$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listLgpdRetentionPolicies(params?: ListLgpdRetentionPolicies$Params, context?: HttpContext): Observable<Array<LgpdRetentionPolicyDto>> {
    const resp = this.listLgpdRetentionPolicies$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<LgpdRetentionPolicyDto>>): Array<LgpdRetentionPolicyDto> => r.body)
    );
  }

  /** Path part for operation `apiV1ActivitiesIdGet()` */
  static readonly ApiV1ActivitiesIdGetPath = '/api/v1/activities/{id}';

  /**
   * Get activity by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ActivitiesIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ActivitiesIdGet$Response(params: ApiV1ActivitiesIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ActivitiesIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get activity by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ActivitiesIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ActivitiesIdGet(params: ApiV1ActivitiesIdGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ActivitiesIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ActivitiesIdPut()` */
  static readonly ApiV1ActivitiesIdPutPath = '/api/v1/activities/{id}';

  /**
   * Update activity.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ActivitiesIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ActivitiesIdPut$Response(params: ApiV1ActivitiesIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ActivitiesIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update activity.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ActivitiesIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ActivitiesIdPut(params: ApiV1ActivitiesIdPut$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ActivitiesIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ActivitiesIdStartPost()` */
  static readonly ApiV1ActivitiesIdStartPostPath = '/api/v1/activities/{id}/start';

  /**
   * Start activity.
   *
   * Moves an `Open` activity to `InProgress`. No timeline event is emitted; the audit log records the actor.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ActivitiesIdStartPost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ActivitiesIdStartPost$Response(params: ApiV1ActivitiesIdStartPost$Params, context?: HttpContext): Observable<StrictHttpResponse<ActivityDto>> {
    const obs = apiV1ActivitiesIdStartPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Start activity.
   *
   * Moves an `Open` activity to `InProgress`. No timeline event is emitted; the audit log records the actor.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ActivitiesIdStartPost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ActivitiesIdStartPost(params: ApiV1ActivitiesIdStartPost$Params, context?: HttpContext): Observable<ActivityDto> {
    const resp = this.apiV1ActivitiesIdStartPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ActivityDto>): ActivityDto => r.body)
    );
  }

  /** Path part for operation `apiV1ActivitiesIdCompletePost()` */
  static readonly ApiV1ActivitiesIdCompletePostPath = '/api/v1/activities/{id}/complete';

  /**
   * Complete activity.
   *
   * Records who completed it, when, and how it ended. The body is optional so existing integrations keep working; omitting it assumes `Successful`. When the activity is part of a recurring series, the next occurrence is created in the same transaction — retrying the call cannot duplicate it.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ActivitiesIdCompletePost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ActivitiesIdCompletePost$Response(params: ApiV1ActivitiesIdCompletePost$Params, context?: HttpContext): Observable<StrictHttpResponse<ActivityDto>> {
    const obs = apiV1ActivitiesIdCompletePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Complete activity.
   *
   * Records who completed it, when, and how it ended. The body is optional so existing integrations keep working; omitting it assumes `Successful`. When the activity is part of a recurring series, the next occurrence is created in the same transaction — retrying the call cannot duplicate it.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ActivitiesIdCompletePost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ActivitiesIdCompletePost(params: ApiV1ActivitiesIdCompletePost$Params, context?: HttpContext): Observable<ActivityDto> {
    const resp = this.apiV1ActivitiesIdCompletePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ActivityDto>): ActivityDto => r.body)
    );
  }

  /** Path part for operation `apiV1ActivitiesIdCancelPost()` */
  static readonly ApiV1ActivitiesIdCancelPostPath = '/api/v1/activities/{id}/cancel';

  /**
   * Cancel activity.
   *
   * Marks the activity as `Cancelled` — it will not happen, but it stays in the record and in the timeline. This is not the same as deleting it.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ActivitiesIdCancelPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ActivitiesIdCancelPost$Response(params: ApiV1ActivitiesIdCancelPost$Params, context?: HttpContext): Observable<StrictHttpResponse<ActivityDto>> {
    const obs = apiV1ActivitiesIdCancelPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Cancel activity.
   *
   * Marks the activity as `Cancelled` — it will not happen, but it stays in the record and in the timeline. This is not the same as deleting it.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ActivitiesIdCancelPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ActivitiesIdCancelPost(params: ApiV1ActivitiesIdCancelPost$Params, context?: HttpContext): Observable<ActivityDto> {
    const resp = this.apiV1ActivitiesIdCancelPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ActivityDto>): ActivityDto => r.body)
    );
  }

  /** Path part for operation `apiV1ServiceCatalogGet()` */
  static readonly ApiV1ServiceCatalogGetPath = '/api/v1/service-catalog';

  /**
   * Search service catalog items.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ServiceCatalogGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ServiceCatalogGet$Response(params?: ApiV1ServiceCatalogGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ServiceCatalogGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search service catalog items.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ServiceCatalogGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ServiceCatalogGet(params?: ApiV1ServiceCatalogGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ServiceCatalogGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ServiceCatalogPost()` */
  static readonly ApiV1ServiceCatalogPostPath = '/api/v1/service-catalog';

  /**
   * Create service catalog item.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ServiceCatalogPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ServiceCatalogPost$Response(params: ApiV1ServiceCatalogPost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ServiceCatalogPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create service catalog item.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ServiceCatalogPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ServiceCatalogPost(params: ApiV1ServiceCatalogPost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ServiceCatalogPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ServiceCatalogIdGet()` */
  static readonly ApiV1ServiceCatalogIdGetPath = '/api/v1/service-catalog/{id}';

  /**
   * Get service catalog item by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ServiceCatalogIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ServiceCatalogIdGet$Response(params: ApiV1ServiceCatalogIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ServiceCatalogIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get service catalog item by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ServiceCatalogIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ServiceCatalogIdGet(params: ApiV1ServiceCatalogIdGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ServiceCatalogIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ServiceCatalogIdPut()` */
  static readonly ApiV1ServiceCatalogIdPutPath = '/api/v1/service-catalog/{id}';

  /**
   * Update service catalog item.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ServiceCatalogIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ServiceCatalogIdPut$Response(params: ApiV1ServiceCatalogIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ServiceCatalogIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update service catalog item.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ServiceCatalogIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1ServiceCatalogIdPut(params: ApiV1ServiceCatalogIdPut$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ServiceCatalogIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `deleteServiceCatalogItem()` */
  static readonly DeleteServiceCatalogItemPath = '/api/v1/service-catalog/{id}';

  /**
   * Delete a service catalog item that was never used.
   *
   * Hard delete, allowed only for an item no proposal ever cited — including proposals that are soft-deleted, because a restored proposal must come back resolving what it cites. An item already in use answers `409` naming the dependency and the count: "could not delete" would send the user hunting for where.
   *
   * For an item in use the path is deactivation, which stops offering it in new compositions without touching the document the client already received. The reason is required and recorded in the audit log: six months later "who deleted it" answers nothing without "why" next to it, because the item itself no longer exists to explain.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteServiceCatalogItem()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteServiceCatalogItem$Response(params: DeleteServiceCatalogItem$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteServiceCatalogItem(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete a service catalog item that was never used.
   *
   * Hard delete, allowed only for an item no proposal ever cited — including proposals that are soft-deleted, because a restored proposal must come back resolving what it cites. An item already in use answers `409` naming the dependency and the count: "could not delete" would send the user hunting for where.
   *
   * For an item in use the path is deactivation, which stops offering it in new compositions without touching the document the client already received. The reason is required and recorded in the audit log: six months later "who deleted it" answers nothing without "why" next to it, because the item itself no longer exists to explain.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteServiceCatalogItem$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteServiceCatalogItem(params: DeleteServiceCatalogItem$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteServiceCatalogItem$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ServiceCatalogIdDeactivatePost()` */
  static readonly ApiV1ServiceCatalogIdDeactivatePostPath = '/api/v1/service-catalog/{id}/deactivate';

  /**
   * Deactivate service catalog item.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ServiceCatalogIdDeactivatePost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ServiceCatalogIdDeactivatePost$Response(params: ApiV1ServiceCatalogIdDeactivatePost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ServiceCatalogIdDeactivatePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate service catalog item.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ServiceCatalogIdDeactivatePost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ServiceCatalogIdDeactivatePost(params: ApiV1ServiceCatalogIdDeactivatePost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ServiceCatalogIdDeactivatePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1ServiceCatalogIdActivatePost()` */
  static readonly ApiV1ServiceCatalogIdActivatePostPath = '/api/v1/service-catalog/{id}/activate';

  /**
   * Reactivate service catalog item.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1ServiceCatalogIdActivatePost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ServiceCatalogIdActivatePost$Response(params: ApiV1ServiceCatalogIdActivatePost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1ServiceCatalogIdActivatePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reactivate service catalog item.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1ServiceCatalogIdActivatePost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1ServiceCatalogIdActivatePost(params: ApiV1ServiceCatalogIdActivatePost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1ServiceCatalogIdActivatePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1LaborRolesGet()` */
  static readonly ApiV1LaborRolesGetPath = '/api/v1/labor-roles';

  /**
   * Search labor roles.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1LaborRolesGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1LaborRolesGet$Response(params?: ApiV1LaborRolesGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1LaborRolesGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search labor roles.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1LaborRolesGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1LaborRolesGet(params?: ApiV1LaborRolesGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1LaborRolesGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1LaborRolesPost()` */
  static readonly ApiV1LaborRolesPostPath = '/api/v1/labor-roles';

  /**
   * Create labor role.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1LaborRolesPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1LaborRolesPost$Response(params: ApiV1LaborRolesPost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1LaborRolesPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create labor role.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1LaborRolesPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1LaborRolesPost(params: ApiV1LaborRolesPost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1LaborRolesPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1LaborRolesIdGet()` */
  static readonly ApiV1LaborRolesIdGetPath = '/api/v1/labor-roles/{id}';

  /**
   * Get labor role by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1LaborRolesIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1LaborRolesIdGet$Response(params: ApiV1LaborRolesIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1LaborRolesIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get labor role by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1LaborRolesIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1LaborRolesIdGet(params: ApiV1LaborRolesIdGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1LaborRolesIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1LaborRolesIdPut()` */
  static readonly ApiV1LaborRolesIdPutPath = '/api/v1/labor-roles/{id}';

  /**
   * Update labor role.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1LaborRolesIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1LaborRolesIdPut$Response(params: ApiV1LaborRolesIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1LaborRolesIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update labor role.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1LaborRolesIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1LaborRolesIdPut(params: ApiV1LaborRolesIdPut$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1LaborRolesIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `deleteLaborRole()` */
  static readonly DeleteLaborRolePath = '/api/v1/labor-roles/{id}';

  /**
   * Delete a labor role that was never used.
   *
   * Hard delete, allowed only for a role no estimate line and no rate card ever pointed at — including soft-deleted estimates, because a restored estimate must come back resolving the role its lines cite. A role already in use answers `409` naming the dependency and the count.
   *
   * For a role in use the path is deactivation, which stops offering it in new compositions and new prices without rewriting the estimates already composed with it. The reason is required and recorded in the audit log: the role itself no longer exists to explain why it left.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deleteLaborRole()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteLaborRole$Response(params: DeleteLaborRole$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deleteLaborRole(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete a labor role that was never used.
   *
   * Hard delete, allowed only for a role no estimate line and no rate card ever pointed at — including soft-deleted estimates, because a restored estimate must come back resolving the role its lines cite. A role already in use answers `409` naming the dependency and the count.
   *
   * For a role in use the path is deactivation, which stops offering it in new compositions and new prices without rewriting the estimates already composed with it. The reason is required and recorded in the audit log: the role itself no longer exists to explain why it left.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deleteLaborRole$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deleteLaborRole(params: DeleteLaborRole$Params, context?: HttpContext): Observable<void> {
    const resp = this.deleteLaborRole$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1LaborRolesIdDeactivatePost()` */
  static readonly ApiV1LaborRolesIdDeactivatePostPath = '/api/v1/labor-roles/{id}/deactivate';

  /**
   * Deactivate labor role.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1LaborRolesIdDeactivatePost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1LaborRolesIdDeactivatePost$Response(params: ApiV1LaborRolesIdDeactivatePost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1LaborRolesIdDeactivatePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate labor role.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1LaborRolesIdDeactivatePost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1LaborRolesIdDeactivatePost(params: ApiV1LaborRolesIdDeactivatePost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1LaborRolesIdDeactivatePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1LaborRolesIdActivatePost()` */
  static readonly ApiV1LaborRolesIdActivatePostPath = '/api/v1/labor-roles/{id}/activate';

  /**
   * Reactivate labor role.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1LaborRolesIdActivatePost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1LaborRolesIdActivatePost$Response(params: ApiV1LaborRolesIdActivatePost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1LaborRolesIdActivatePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reactivate labor role.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1LaborRolesIdActivatePost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1LaborRolesIdActivatePost(params: ApiV1LaborRolesIdActivatePost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1LaborRolesIdActivatePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1RateCardGet()` */
  static readonly ApiV1RateCardGetPath = '/api/v1/rate-card';

  /**
   * Search rate card rates.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1RateCardGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1RateCardGet$Response(params?: ApiV1RateCardGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1RateCardGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search rate card rates.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1RateCardGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1RateCardGet(params?: ApiV1RateCardGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1RateCardGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1RateCardPost()` */
  static readonly ApiV1RateCardPostPath = '/api/v1/rate-card';

  /**
   * Create rate card rate.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1RateCardPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1RateCardPost$Response(params: ApiV1RateCardPost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1RateCardPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create rate card rate.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1RateCardPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1RateCardPost(params: ApiV1RateCardPost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1RateCardPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1RateCardCurrentGet()` */
  static readonly ApiV1RateCardCurrentGetPath = '/api/v1/rate-card/current';

  /**
   * Get current rate by labor role and date.
   *
   * Without `referenceDate` the answer is today's price. A past date still answers, and that is what explains why an old estimate charged what it charged: the estimate line stores the value, the rate card period stores where it came from.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1RateCardCurrentGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1RateCardCurrentGet$Response(params: ApiV1RateCardCurrentGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1RateCardCurrentGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get current rate by labor role and date.
   *
   * Without `referenceDate` the answer is today's price. A past date still answers, and that is what explains why an old estimate charged what it charged: the estimate line stores the value, the rate card period stores where it came from.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1RateCardCurrentGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1RateCardCurrentGet(params: ApiV1RateCardCurrentGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1RateCardCurrentGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1RateCardIdGet()` */
  static readonly ApiV1RateCardIdGetPath = '/api/v1/rate-card/{id}';

  /**
   * Get rate card rate by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1RateCardIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1RateCardIdGet$Response(params: ApiV1RateCardIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1RateCardIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get rate card rate by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1RateCardIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1RateCardIdGet(params: ApiV1RateCardIdGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1RateCardIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1RateCardIdPut()` */
  static readonly ApiV1RateCardIdPutPath = '/api/v1/rate-card/{id}';

  /**
   * Update rate card rate.
   *
   * Once a period has taken effect, hourly rate, currency, labor role and start date are frozen: the period is what explains the value an estimate already applied, and the estimate line stores the number without storing where it came from. A price change is a new period, not an edit of the old one. Notes stay editable, and so does the end of an open period — forward only, since closing into the past would orphan the estimates priced in the gap that disappeared.
   *
   * A period that has not started yet — a scheduled adjustment — is fully editable.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1RateCardIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1RateCardIdPut$Response(params: ApiV1RateCardIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1RateCardIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update rate card rate.
   *
   * Once a period has taken effect, hourly rate, currency, labor role and start date are frozen: the period is what explains the value an estimate already applied, and the estimate line stores the number without storing where it came from. A price change is a new period, not an edit of the old one. Notes stay editable, and so does the end of an open period — forward only, since closing into the past would orphan the estimates priced in the gap that disappeared.
   *
   * A period that has not started yet — a scheduled adjustment — is fully editable.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1RateCardIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1RateCardIdPut(params: ApiV1RateCardIdPut$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1RateCardIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1RateCardIdDelete()` */
  static readonly ApiV1RateCardIdDeletePath = '/api/v1/rate-card/{id}';

  /**
   * Delete rate card rate.
   *
   * Only a period that has not taken effect yet — typically a scheduled adjustment saved with the wrong date and corrected before it counted. From the moment it starts to apply, the path is closing the period, not deleting it.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1RateCardIdDelete()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1RateCardIdDelete$Response(params: ApiV1RateCardIdDelete$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1RateCardIdDelete(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delete rate card rate.
   *
   * Only a period that has not taken effect yet — typically a scheduled adjustment saved with the wrong date and corrected before it counted. From the moment it starts to apply, the path is closing the period, not deleting it.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1RateCardIdDelete$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1RateCardIdDelete(params: ApiV1RateCardIdDelete$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1RateCardIdDelete$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `closeRateCardRate()` */
  static readonly CloseRateCardRatePath = '/api/v1/rate-card/{id}/close';

  /**
   * Close a rate card period.
   *
   * The safe path for "this price does not apply any more". Before it existed the only way to stop applying a price was the full `PUT`, which meant resending the very price being retired — and that was the door through which the historical value was lost.
   *
   * `validTo` null means "stops applying now". Closing before today is refused.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `closeRateCardRate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  closeRateCardRate$Response(params: CloseRateCardRate$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = closeRateCardRate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Close a rate card period.
   *
   * The safe path for "this price does not apply any more". Before it existed the only way to stop applying a price was the full `PUT`, which meant resending the very price being retired — and that was the door through which the historical value was lost.
   *
   * `validTo` null means "stops applying now". Closing before today is refused.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `closeRateCardRate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  closeRateCardRate(params: CloseRateCardRate$Params, context?: HttpContext): Observable<void> {
    const resp = this.closeRateCardRate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1PricingTemplatesGet()` */
  static readonly ApiV1PricingTemplatesGetPath = '/api/v1/pricing-templates';

  /**
   * Search pricing templates.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1PricingTemplatesGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1PricingTemplatesGet$Response(params?: ApiV1PricingTemplatesGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1PricingTemplatesGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search pricing templates.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1PricingTemplatesGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1PricingTemplatesGet(params?: ApiV1PricingTemplatesGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1PricingTemplatesGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1PricingTemplatesPost()` */
  static readonly ApiV1PricingTemplatesPostPath = '/api/v1/pricing-templates';

  /**
   * Create pricing template.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1PricingTemplatesPost()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1PricingTemplatesPost$Response(params: ApiV1PricingTemplatesPost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1PricingTemplatesPost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create pricing template.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1PricingTemplatesPost$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1PricingTemplatesPost(params: ApiV1PricingTemplatesPost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1PricingTemplatesPost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1PricingTemplatesIdGet()` */
  static readonly ApiV1PricingTemplatesIdGetPath = '/api/v1/pricing-templates/{id}';

  /**
   * Get pricing template by id.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1PricingTemplatesIdGet()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1PricingTemplatesIdGet$Response(params: ApiV1PricingTemplatesIdGet$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1PricingTemplatesIdGet(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get pricing template by id.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1PricingTemplatesIdGet$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1PricingTemplatesIdGet(params: ApiV1PricingTemplatesIdGet$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1PricingTemplatesIdGet$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1PricingTemplatesIdPut()` */
  static readonly ApiV1PricingTemplatesIdPutPath = '/api/v1/pricing-templates/{id}';

  /**
   * Update pricing template.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1PricingTemplatesIdPut()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1PricingTemplatesIdPut$Response(params: ApiV1PricingTemplatesIdPut$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1PricingTemplatesIdPut(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update pricing template.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1PricingTemplatesIdPut$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  apiV1PricingTemplatesIdPut(params: ApiV1PricingTemplatesIdPut$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1PricingTemplatesIdPut$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1PricingTemplatesIdDeactivatePost()` */
  static readonly ApiV1PricingTemplatesIdDeactivatePostPath = '/api/v1/pricing-templates/{id}/deactivate';

  /**
   * Deactivate pricing template.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1PricingTemplatesIdDeactivatePost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1PricingTemplatesIdDeactivatePost$Response(params: ApiV1PricingTemplatesIdDeactivatePost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1PricingTemplatesIdDeactivatePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate pricing template.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1PricingTemplatesIdDeactivatePost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1PricingTemplatesIdDeactivatePost(params: ApiV1PricingTemplatesIdDeactivatePost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1PricingTemplatesIdDeactivatePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `apiV1PricingTemplatesIdActivatePost()` */
  static readonly ApiV1PricingTemplatesIdActivatePostPath = '/api/v1/pricing-templates/{id}/activate';

  /**
   * Reactivate pricing template.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `apiV1PricingTemplatesIdActivatePost()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1PricingTemplatesIdActivatePost$Response(params: ApiV1PricingTemplatesIdActivatePost$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = apiV1PricingTemplatesIdActivatePost(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reactivate pricing template.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `apiV1PricingTemplatesIdActivatePost$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  apiV1PricingTemplatesIdActivatePost(params: ApiV1PricingTemplatesIdActivatePost$Params, context?: HttpContext): Observable<void> {
    const resp = this.apiV1PricingTemplatesIdActivatePost$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `analyticsPipeline()` */
  static readonly AnalyticsPipelinePath = '/api/v1/analytics/pipeline';

  /**
   * Commercial pipeline metrics.
   *
   * O estado do funil agora e o dinheiro que ele representa. As formulas vivem no dominio
   * (`OpportunityCommercialMetrics` e `CommercialMetrics`) e tem teste de tabela; o Web nao
   * recalcula nada.
   *
   * Ausencia de dado nao vira zero: `weightedPipeline` e nulo quando nenhum negocio aberto
   * tem probabilidade estimada, `averageTicket` e nulo sem ganhos com valor informado, e
   * `tcv` e nulo quando todo o funil aberto tem prazo indeterminado —
   * `tcvIndeterminateCount` diz quantos ficaram de fora.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `analyticsPipeline()` instead.
   *
   * This method doesn't expect any request body.
   */
  analyticsPipeline$Response(params?: AnalyticsPipeline$Params, context?: HttpContext): Observable<StrictHttpResponse<PipelineAnalyticsDto>> {
    const obs = analyticsPipeline(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Commercial pipeline metrics.
   *
   * O estado do funil agora e o dinheiro que ele representa. As formulas vivem no dominio
   * (`OpportunityCommercialMetrics` e `CommercialMetrics`) e tem teste de tabela; o Web nao
   * recalcula nada.
   *
   * Ausencia de dado nao vira zero: `weightedPipeline` e nulo quando nenhum negocio aberto
   * tem probabilidade estimada, `averageTicket` e nulo sem ganhos com valor informado, e
   * `tcv` e nulo quando todo o funil aberto tem prazo indeterminado —
   * `tcvIndeterminateCount` diz quantos ficaram de fora.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `analyticsPipeline$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  analyticsPipeline(params?: AnalyticsPipeline$Params, context?: HttpContext): Observable<PipelineAnalyticsDto> {
    const resp = this.analyticsPipeline$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<PipelineAnalyticsDto>): PipelineAnalyticsDto => r.body)
    );
  }

  /** Path part for operation `analyticsConversion()` */
  static readonly AnalyticsConversionPath = '/api/v1/analytics/conversion';

  /**
   * Commercial conversion metrics.
   *
   * Como o funil se moveu no periodo: ganho, perda, conversao de lead, ciclo de venda e os
   * motivos registrados.
   *
   * Toda taxa carrega numerador e denominador, e `value` e **nulo** quando o denominador e
   * zero — "0%" afirmaria que a equipe perdeu tudo, quando o que houve foi nao ter fechado
   * nada no periodo.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `analyticsConversion()` instead.
   *
   * This method doesn't expect any request body.
   */
  analyticsConversion$Response(params?: AnalyticsConversion$Params, context?: HttpContext): Observable<StrictHttpResponse<ConversionAnalyticsDto>> {
    const obs = analyticsConversion(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Commercial conversion metrics.
   *
   * Como o funil se moveu no periodo: ganho, perda, conversao de lead, ciclo de venda e os
   * motivos registrados.
   *
   * Toda taxa carrega numerador e denominador, e `value` e **nulo** quando o denominador e
   * zero — "0%" afirmaria que a equipe perdeu tudo, quando o que houve foi nao ter fechado
   * nada no periodo.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `analyticsConversion$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  analyticsConversion(params?: AnalyticsConversion$Params, context?: HttpContext): Observable<ConversionAnalyticsDto> {
    const resp = this.analyticsConversion$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ConversionAnalyticsDto>): ConversionAnalyticsDto => r.body)
    );
  }

  /** Path part for operation `globalSearch()` */
  static readonly GlobalSearchPath = '/api/v1/search';

  /**
   * Search relevant CRM entities.
   *
   * Busca por tipo, com ranking e autorizacao no servidor. Cada fonte e consultada apenas se
   * o usuario tem a capability daquela tela (`leads.read`, `users.read`, `catalog.read`...);
   * os tipos negados voltam em `skippedForPermission`, para a tela poder dizer "voce nao tem
   * acesso a esse tipo" em vez de fingir que nao existe nada com esse nome.
   *
   * Cada tipo tem teto proprio de resultados, para que um tipo com muitos registros nao
   * enterre os demais. Termos com menos de 2 caracteres nao consultam nada.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `globalSearch()` instead.
   *
   * This method doesn't expect any request body.
   */
  globalSearch$Response(params: GlobalSearch$Params, context?: HttpContext): Observable<StrictHttpResponse<GlobalSearchResponseDto>> {
    const obs = globalSearch(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Search relevant CRM entities.
   *
   * Busca por tipo, com ranking e autorizacao no servidor. Cada fonte e consultada apenas se
   * o usuario tem a capability daquela tela (`leads.read`, `users.read`, `catalog.read`...);
   * os tipos negados voltam em `skippedForPermission`, para a tela poder dizer "voce nao tem
   * acesso a esse tipo" em vez de fingir que nao existe nada com esse nome.
   *
   * Cada tipo tem teto proprio de resultados, para que um tipo com muitos registros nao
   * enterre os demais. Termos com menos de 2 caracteres nao consultam nada.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `globalSearch$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  globalSearch(params: GlobalSearch$Params, context?: HttpContext): Observable<GlobalSearchResponseDto> {
    const resp = this.globalSearch$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<GlobalSearchResponseDto>): GlobalSearchResponseDto => r.body)
    );
  }

}
