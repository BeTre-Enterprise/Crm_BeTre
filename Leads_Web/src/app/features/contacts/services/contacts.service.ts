import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiApiService, ContactsApiService, type ContactOverview } from '@core/api/generated';
import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  ContactDto,
  ContactFilters,
  ContactPage,
  ContactUpsertRequest,
  DuplicateCandidateDto,
  MergeRequest,
  MergeResult,
} from '../models/contacts.models';

@Injectable({ providedIn: 'root' })
export class ContactsService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);
  private readonly api = inject(ApiApiService);
  private readonly contactsApi = inject(ContactsApiService);

  search(filters: ContactFilters): Observable<ContactPage> {
    return this.http.get<ContactPage>(this.url('/api/v1/contacts'), {
      params: toHttpParams(filters),
    });
  }

  byCompany(companyId: string): Observable<ContactPage> {
    return this.http.get<ContactPage>(this.url(`/api/v1/companies/${companyId}/contacts`), {
      params: toHttpParams({ page: 1, pageSize: 50, sortBy: 'name', sortDir: 'asc' }),
    });
  }

  /**
   * A pessoa e o trabalho em volta dela numa resposta só.
   *
   * O detalhe do contato montava a tela com chamadas separadas para o contato, para as
   * oportunidades e para as atividades — cada uma com o seu tempo e o seu jeito de falhar.
   */
  overview(id: string): Observable<ContactOverview> {
    return this.contactsApi.getContactOverview({ id });
  }

  getById(id: string): Observable<ContactDto> {
    return this.http.get<ContactDto>(this.url(`/api/v1/contacts/${id}`));
  }

  create(body: ContactUpsertRequest): Observable<ContactDto> {
    return this.http.post<ContactDto>(this.url('/api/v1/contacts'), body);
  }

  update(id: string, body: ContactUpsertRequest): Observable<ContactDto> {
    return this.http.put<ContactDto>(this.url(`/api/v1/contacts/${id}`), body);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(this.url(`/api/v1/contacts/${id}`));
  }

  duplicates(contactId: string): Observable<{ candidates?: DuplicateCandidateDto[] }> {
    return this.api.getContactDuplicates({ contactId });
  }

  merge(winnerId: string, body: MergeRequest): Observable<MergeResult> {
    return this.api.mergeContact({ winnerId, body });
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
