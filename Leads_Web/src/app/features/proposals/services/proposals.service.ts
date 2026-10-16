import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  CommercialAgreementDto,
  PagedResult,
  ProposalDetailsDto,
  ProposalDto,
  ProposalFilters,
  ProposalFromEstimateRequest,
  ProposalRejectRequest,
  ProposalSendRequest,
  ProposalUpsertRequest,
  ProposalVersionSummaryDto,
  ServiceCatalogOption,
} from '../models/proposals.models';

@Injectable({ providedIn: 'root' })
export class ProposalsService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  search(filters: ProposalFilters): Observable<PagedResult<ProposalDto>> {
    return this.http.get<PagedResult<ProposalDto>>(this.url('/api/v1/proposals'), {
      params: toHttpParams({ ...filters }),
    });
  }

  getById(id: string): Observable<ProposalDetailsDto> {
    return this.http.get<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}`));
  }

  downloadDocument(id: string): Observable<Blob> {
    return this.http.get(this.url(`/api/v1/proposals/${id}/document.pdf`), {
      responseType: 'blob',
    });
  }

  create(opportunityId: string, body: ProposalUpsertRequest): Observable<ProposalDetailsDto> {
    return this.http.post<ProposalDetailsDto>(
      this.url(`/api/v1/opportunities/${opportunityId}/proposals`),
      body,
    );
  }

  createFromEstimate(body: ProposalFromEstimateRequest): Observable<ProposalDetailsDto> {
    return this.http.post<ProposalDetailsDto>(this.url('/api/v1/proposals/from-estimate'), body);
  }

  update(id: string, body: ProposalUpsertRequest): Observable<ProposalDetailsDto> {
    return this.http.put<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}`), body);
  }

  send(id: string, body: ProposalSendRequest): Observable<ProposalDetailsDto> {
    return this.http.post<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}/send`), body);
  }

  /**
   * Abre a versão seguinte a partir de uma já apresentada ao cliente.
   *
   * Substitui `returnToDraft`, que chamava `/return-to-draft` — rota **removida da API** na
   * Issue Leads_API#60. Como este serviço fala HTTP cru com modelos locais, a remoção não
   * quebrou o build: o botão continuou na tela e só falhava no clique, na mão do usuário.
   */
  createRevision(id: string, reason: string): Observable<ProposalDetailsDto> {
    return this.http.post<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}/revisions`), {
      reason,
    });
  }

  /** As versões do negócio, da mais antiga para a mais nova. */
  versions(opportunityId: string): Observable<readonly ProposalVersionSummaryDto[]> {
    return this.http.get<readonly ProposalVersionSummaryDto[]>(
      this.url(`/api/v1/opportunities/${opportunityId}/proposals/versions`),
    );
  }

  /** A empresa retira a proposta antes de o cliente decidir. Não é recusa. */
  cancel(id: string, reason: string): Observable<ProposalDetailsDto> {
    return this.http.post<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}/cancel`), {
      reason,
    });
  }

  /** Tira a proposta das listas do dia. Nada sai da tabela, e volta por `restore`. */
  remove(id: string, reason: string): Observable<ProposalDetailsDto> {
    return this.http.delete<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}`), {
      params: toHttpParams({ reason }),
    });
  }

  restore(id: string): Observable<ProposalDetailsDto> {
    return this.http.post<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}/restore`), {});
  }

  /**
   * Apaga da tabela — só o rascunho que nunca participou de nada.
   *
   * A API responde `409` com a lista de impedimentos quando não é seguro, e a tela mostra
   * essa lista: "não pode" sem "por quê" faz quem opera tentar de novo pela lateral.
   */
  hardDelete(id: string, reason: string): Observable<void> {
    return this.http.delete<void>(this.url(`/api/v1/proposals/${id}`), {
      params: toHttpParams({ reason, permanent: true }),
    });
  }

  /** O acordo comercial do negócio, se ele já foi fechado. */
  agreement(opportunityId: string): Observable<CommercialAgreementDto> {
    return this.http.get<CommercialAgreementDto>(
      this.url(`/api/v1/opportunities/${opportunityId}/commercial-agreement`),
    );
  }

  accept(id: string): Observable<ProposalDetailsDto> {
    return this.http.post<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}/accept`), {});
  }

  reject(id: string, body: ProposalRejectRequest): Observable<ProposalDetailsDto> {
    return this.http.post<ProposalDetailsDto>(this.url(`/api/v1/proposals/${id}/reject`), body);
  }

  serviceCatalog(): Observable<PagedResult<ServiceCatalogOption>> {
    return this.http.get<PagedResult<ServiceCatalogOption>>(this.url('/api/v1/service-catalog'), {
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
