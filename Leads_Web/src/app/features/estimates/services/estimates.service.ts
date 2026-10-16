import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  EstimateDetailsDto,
  EstimateDto,
  EstimateFilters,
  EstimateUpsertRequest,
  LaborRoleDto,
  PagedResult,
} from '../models/estimates.models';

@Injectable({ providedIn: 'root' })
export class EstimatesService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  search(filters: EstimateFilters): Observable<PagedResult<EstimateDto>> {
    return this.http.get<PagedResult<EstimateDto>>(this.url('/api/v1/estimates'), {
      params: toHttpParams({ ...filters }),
    });
  }

  getById(id: string): Observable<EstimateDetailsDto> {
    return this.http.get<EstimateDetailsDto>(this.url(`/api/v1/estimates/${id}`));
  }

  create(opportunityId: string, body: EstimateUpsertRequest): Observable<EstimateDetailsDto> {
    return this.http.post<EstimateDetailsDto>(
      this.url(`/api/v1/opportunities/${opportunityId}/estimates`),
      body,
    );
  }

  update(id: string, body: EstimateUpsertRequest): Observable<EstimateDetailsDto> {
    return this.http.put<EstimateDetailsDto>(this.url(`/api/v1/estimates/${id}`), body);
  }

  /**
   * Aprova, conferindo a versão quando ela é conhecida.
   *
   * Aprovar é decidir olhando números: se alguém editou o rascunho depois que a tela carregou,
   * aprovar às cegas congela um valor que quem aprovou nunca viu. A API responde `409` nesse
   * caso.
   */
  approve(id: string, rowVersion?: string | number[] | null): Observable<EstimateDetailsDto> {
    return this.http.post<EstimateDetailsDto>(this.url(`/api/v1/estimates/${id}/approve`), {
      rowVersion: rowVersion ?? null,
    });
  }

  /**
   * Muda a ordem das linhas sem tocar em conteúdo.
   *
   * Operação própria, e não um `PUT` do documento: reordenar não altera preço, horas nem
   * descrição, e passar pela edição completa faria um arrastar-e-soltar reenviar — e
   * recalcular — tudo o que ele não mexe.
   *
   * `lineIds` é a sequência completa; `rowVersion` é obrigatório, porque a ordem é justamente
   * o tipo de mudança que a próxima gravação apagaria sem deixar rastro.
   */
  reorderLines(
    id: string,
    lineIds: readonly string[],
    rowVersion: string | number[] | null,
  ): Observable<EstimateDetailsDto> {
    return this.http.put<EstimateDetailsDto>(this.url(`/api/v1/estimates/${id}/lines/order`), {
      lineIds,
      rowVersion,
    });
  }

  clone(id: string): Observable<EstimateDetailsDto> {
    return this.http.post<EstimateDetailsDto>(this.url(`/api/v1/estimates/${id}/clone`), {});
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(this.url(`/api/v1/estimates/${id}`));
  }

  laborRoles(): Observable<PagedResult<LaborRoleDto>> {
    return this.http.get<PagedResult<LaborRoleDto>>(this.url('/api/v1/labor-roles'), {
      params: toHttpParams({
        page: 1,
        pageSize: 100,
        isActive: true,
        sortBy: 'name',
        sortDir: 'asc',
      }),
    });
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
