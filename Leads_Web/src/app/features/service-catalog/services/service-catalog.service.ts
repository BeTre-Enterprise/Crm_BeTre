import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  PagedResult,
  ServiceCatalogFilters,
  ServiceCatalogItemDto,
  ServiceCatalogUpsertRequest,
} from '../models/service-catalog.models';

@Injectable({ providedIn: 'root' })
export class ServiceCatalogService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  search(filters: ServiceCatalogFilters): Observable<PagedResult<ServiceCatalogItemDto>> {
    return this.http.get<PagedResult<ServiceCatalogItemDto>>(this.url('/api/v1/service-catalog'), {
      params: toHttpParams({ ...filters }),
    });
  }

  getById(id: string): Observable<ServiceCatalogItemDto> {
    return this.http.get<ServiceCatalogItemDto>(this.url(`/api/v1/service-catalog/${id}`));
  }

  create(body: ServiceCatalogUpsertRequest): Observable<ServiceCatalogItemDto> {
    return this.http.post<ServiceCatalogItemDto>(this.url('/api/v1/service-catalog'), body);
  }

  update(id: string, body: ServiceCatalogUpsertRequest): Observable<ServiceCatalogItemDto> {
    return this.http.put<ServiceCatalogItemDto>(this.url(`/api/v1/service-catalog/${id}`), body);
  }

  deactivate(id: string): Observable<ServiceCatalogItemDto> {
    return this.http.post<ServiceCatalogItemDto>(
      this.url(`/api/v1/service-catalog/${id}/deactivate`),
      {},
    );
  }

  activate(id: string): Observable<ServiceCatalogItemDto> {
    return this.http.post<ServiceCatalogItemDto>(
      this.url(`/api/v1/service-catalog/${id}/activate`),
      {},
    );
  }

  /**
   * Exclusão do item cadastrado por engano.
   *
   * Só passa quando nenhuma proposta cita o item — incluindo as apagadas, porque uma proposta
   * restaurada precisa voltar resolvendo o que ela cita. A API responde `409` com a contagem.
   */
  remove(id: string, reason: string): Observable<void> {
    return this.http.delete<void>(this.url(`/api/v1/service-catalog/${id}`), {
      params: toHttpParams({ reason }),
    });
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
