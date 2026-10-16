import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  LaborRoleDto,
  LaborRoleFilters,
  LaborRoleUpsertRequest,
  PagedResult,
  RateCardFilters,
  RateCardRateDto,
  RateCardCloseRequest,
  RateCardUpsertRequest,
} from '../models/rate-card.models';

@Injectable({ providedIn: 'root' })
export class RateCardService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  searchLaborRoles(filters: LaborRoleFilters): Observable<PagedResult<LaborRoleDto>> {
    return this.http.get<PagedResult<LaborRoleDto>>(this.url('/api/v1/labor-roles'), {
      params: toHttpParams({ ...filters }),
    });
  }

  getLaborRole(id: string): Observable<LaborRoleDto> {
    return this.http.get<LaborRoleDto>(this.url(`/api/v1/labor-roles/${id}`));
  }

  createLaborRole(body: LaborRoleUpsertRequest): Observable<LaborRoleDto> {
    return this.http.post<LaborRoleDto>(this.url('/api/v1/labor-roles'), body);
  }

  updateLaborRole(id: string, body: LaborRoleUpsertRequest): Observable<LaborRoleDto> {
    return this.http.put<LaborRoleDto>(this.url(`/api/v1/labor-roles/${id}`), body);
  }

  deactivateLaborRole(id: string): Observable<LaborRoleDto> {
    return this.http.post<LaborRoleDto>(this.url(`/api/v1/labor-roles/${id}/deactivate`), {});
  }

  activateLaborRole(id: string): Observable<LaborRoleDto> {
    return this.http.post<LaborRoleDto>(this.url(`/api/v1/labor-roles/${id}/activate`), {});
  }

  /**
   * Exclusão do papel cadastrado por engano.
   *
   * Só passa quando nenhuma linha de estimativa e nenhuma faixa de preço apontam para ele; a
   * API responde `409` com a contagem das dependências, e o motivo fica na auditoria — depois
   * da exclusão é o que sobra para explicar.
   */
  deleteLaborRole(id: string, reason: string): Observable<void> {
    return this.http.delete<void>(this.url(`/api/v1/labor-roles/${id}`), {
      params: toHttpParams({ reason }),
    });
  }

  searchRates(filters: RateCardFilters): Observable<PagedResult<RateCardRateDto>> {
    return this.http.get<PagedResult<RateCardRateDto>>(this.url('/api/v1/rate-card'), {
      params: toHttpParams({ ...filters }),
    });
  }

  getRate(id: string): Observable<RateCardRateDto> {
    return this.http.get<RateCardRateDto>(this.url(`/api/v1/rate-card/${id}`));
  }

  getCurrentRate(
    laborRoleId: string,
    referenceDate: string,
    currency?: string | null,
  ): Observable<RateCardRateDto> {
    return this.http.get<RateCardRateDto>(this.url('/api/v1/rate-card/current'), {
      params: toHttpParams({ laborRoleId, referenceDate, currency }),
    });
  }

  createRate(body: RateCardUpsertRequest): Observable<RateCardRateDto> {
    return this.http.post<RateCardRateDto>(this.url('/api/v1/rate-card'), body);
  }

  updateRate(id: string, body: RateCardUpsertRequest): Observable<RateCardRateDto> {
    return this.http.put<RateCardRateDto>(this.url(`/api/v1/rate-card/${id}`), body);
  }

  deleteRate(id: string): Observable<void> {
    return this.http.delete<void>(this.url(`/api/v1/rate-card/${id}`));
  }

  /**
   * Encerra a vigência de uma faixa.
   *
   * É o caminho para "este preço não vale mais". Editar a faixa vigente para trocar o valor é
   * recusado pela API: ela explica o preço de estimativas já montadas, e reescrevê-la apagaria
   * a origem daquele número. Reajuste é faixa nova.
   */
  closeRate(id: string, body: RateCardCloseRequest): Observable<RateCardRateDto> {
    return this.http.post<RateCardRateDto>(this.url(`/api/v1/rate-card/${id}/close`), body);
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
