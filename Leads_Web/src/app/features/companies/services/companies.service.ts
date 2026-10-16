import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiApiService, CompaniesApiService } from '@core/api/generated';
import type { CompanyOverview } from '@core/api/generated';
import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  AttachmentMetadataCreateRequest,
  AttachmentMetadataDto,
  CompanyDto,
  CompanyFilters,
  CompanyPage,
  CompanyUpsertRequest,
  ContactPage,
  DuplicateCandidateDto,
  MergeRequest,
  NoteCreateRequest,
  NoteDto,
  PagedAttachmentMetadata,
  PagedNotes,
  PagedOpportunityList,
  PagedTimelineItems,
} from '../models/companies.models';

@Injectable({ providedIn: 'root' })
export class CompaniesService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);
  private readonly api = inject(ApiApiService);
  private readonly companiesApi = inject(CompaniesApiService);

  search(filters: CompanyFilters): Observable<CompanyPage> {
    return this.http.get<CompanyPage>(this.url('/api/v1/companies'), {
      params: toHttpParams(filters),
    });
  }

  /**
   * A conta inteira para a primeira pintura.
   *
   * A tela fazia tres chamadas — empresa, contatos, oportunidades — e juntava tudo aqui:
   * cada uma com o seu tempo, cada uma podendo falhar sozinha, e a ordem de chegada
   * decidindo o que aparecia primeiro.
   */
  overview(id: string): Observable<CompanyOverview> {
    return this.companiesApi.getCompanyOverview({ id });
  }

  getById(id: string): Observable<CompanyDto> {
    return this.http.get<CompanyDto>(this.url(`/api/v1/companies/${id}`));
  }

  create(body: CompanyUpsertRequest): Observable<CompanyDto> {
    return this.http.post<CompanyDto>(this.url('/api/v1/companies'), body);
  }

  update(id: string, body: CompanyUpsertRequest): Observable<CompanyDto> {
    return this.http.put<CompanyDto>(this.url(`/api/v1/companies/${id}`), body);
  }

  archive(id: string): Observable<CompanyDto> {
    return this.http.post<CompanyDto>(this.url(`/api/v1/companies/${id}/archive`), {});
  }

  unarchive(id: string): Observable<CompanyDto> {
    return this.http.post<CompanyDto>(this.url(`/api/v1/companies/${id}/unarchive`), {});
  }

  duplicates(companyId: string): Observable<{ candidates?: DuplicateCandidateDto[] }> {
    return this.api.getCompanyDuplicates({ companyId });
  }

  merge(winnerId: string, body: MergeRequest): Observable<unknown> {
    return this.api.mergeCompany({ winnerId, body });
  }

  contacts(companyId: string): Observable<ContactPage> {
    return this.http.get<ContactPage>(this.url('/api/v1/contacts'), {
      params: toHttpParams({ page: 1, pageSize: 50, companyId, sortBy: 'name', sortDir: 'asc' }),
    });
  }

  opportunities(companyId: string): Observable<PagedOpportunityList> {
    return this.api.apiV1OpportunitiesGet({ page: 1, pageSize: 50, companyId });
  }

  timeline(companyId: string): Observable<PagedTimelineItems> {
    return this.api.searchTimeline({
      entityType: 'Company',
      entityId: companyId,
      page: 1,
      pageSize: 20,
    });
  }

  notes(companyId: string): Observable<PagedNotes> {
    return this.api.listNotes({
      entityType: 'Company',
      entityId: companyId,
      page: 1,
      pageSize: 20,
    });
  }

  createNote(companyId: string, text: string): Observable<NoteDto> {
    const body: NoteCreateRequest = { entityType: 'Company', entityId: companyId, text };
    return this.api.createNote({ body });
  }

  attachments(companyId: string): Observable<PagedAttachmentMetadata> {
    return this.api.listAttachmentMetadata({
      entityType: 'Company',
      entityId: companyId,
      page: 1,
      pageSize: 20,
    });
  }

  createAttachment(
    companyId: string,
    body: Omit<AttachmentMetadataCreateRequest, 'entityType' | 'entityId'>,
  ): Observable<AttachmentMetadataDto> {
    return this.api.createAttachmentMetadata({
      body: { ...body, entityType: 'Company', entityId: companyId },
    });
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
