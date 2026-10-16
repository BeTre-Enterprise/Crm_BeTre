import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';

import {
  OpportunitiesApiService,
  type OpportunityCommercialSummary,
  type OpportunityOverview,
  type OpportunityStakeholder,
  type OpportunityStakeholderUpsertRequest,
  type OpportunityTerm,
  type OpportunityTermUpsertRequest,
} from '@core/api/generated';
import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { SUPPRESS_ERROR_TOAST } from '@core/http/error-toast-context';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  OpportunityBoardFilters,
  MarkOpportunityLostRequest,
  MarkOpportunityWonRequest,
  MoveOpportunityStageRequest,
  OpportunityBoardDto,
  OpportunityCategoryDto,
  OpportunityCategoryRequest,
  OpportunityDto,
  OpportunityFilters,
  OpportunityPage,
  OpportunityStageDto,
  OpportunityStageHistoryDto,
  OpportunityUpsertRequest,
} from '../models/opportunities.models';

@Injectable({ providedIn: 'root' })
export class OpportunitiesService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);
  private readonly opportunitiesApi = inject(OpportunitiesApiService);

  search(filters: OpportunityFilters): Observable<OpportunityPage> {
    return this.http.get<OpportunityPage>(this.url('/api/v1/opportunities'), {
      params: toHttpParams(filters),
    });
  }

  /**
   * O board filtrado e medido no servidor.
   *
   * Os filtros eram aplicados em memória sobre o board inteiro, e o ponderado era somado no
   * cliente. Com as colunas paginadas (Leads_API#45), filtrar aqui passaria a esconder
   * cartões sem avisar — e o total continuaria contando o que a tela não mostra.
   */
  board(filters: OpportunityBoardFilters = {}): Observable<OpportunityBoardDto> {
    return this.http.get<OpportunityBoardDto>(this.url('/api/v1/opportunities/board'), {
      params: toHttpParams(filters),
    });
  }

  /**
   * O negócio inteiro numa resposta só.
   *
   * O workspace da oportunidade buscava o registro, o histórico de etapas, as estimativas e
   * as propostas em chamadas separadas — e quem abria a tela via as partes chegarem fora de
   * ordem, sem nunca ver o estado do negócio de uma vez.
   */
  overview(id: string): Observable<OpportunityOverview> {
    return this.opportunitiesApi.getOpportunityOverview({ id });
  }

  /**
   * Os termos comerciais do negocio.
   *
   * Setup, mensalidade e piloto sem cobranca sao linhas proprias (Leads_API#41): o valor
   * unico do negocio nunca conseguiu dizer qual era qual.
   */
  terms(opportunityId: string): Observable<readonly OpportunityTerm[]> {
    return this.opportunitiesApi.listOpportunityTerms({ id: opportunityId });
  }

  createTerm(
    opportunityId: string,
    body: OpportunityTermUpsertRequest,
  ): Observable<OpportunityTerm> {
    return this.opportunitiesApi.createOpportunityTerm({ id: opportunityId, body });
  }

  updateTerm(
    opportunityId: string,
    termId: string,
    body: OpportunityTermUpsertRequest,
  ): Observable<OpportunityTerm> {
    return this.opportunitiesApi.updateOpportunityTerm({ id: opportunityId, termId, body });
  }

  deleteTerm(opportunityId: string, termId: string): Observable<void> {
    return this.opportunitiesApi.deleteOpportunityTerm({ id: opportunityId, termId });
  }

  /**
   * MRR, ARR, TCV e forecast do negocio, calculados no servidor.
   *
   * A tela nao refaz a conta: a mesma pergunta respondida em dois lugares acaba com duas
   * respostas, e a diferenca so aparece no fechamento do mes.
   */
  commercialSummary(opportunityId: string): Observable<OpportunityCommercialSummary> {
    return this.opportunitiesApi.getOpportunityCommercialSummary({ id: opportunityId });
  }

  stakeholders(opportunityId: string): Observable<readonly OpportunityStakeholder[]> {
    return this.opportunitiesApi.listOpportunityStakeholders({ id: opportunityId });
  }

  addStakeholder(
    opportunityId: string,
    body: OpportunityStakeholderUpsertRequest,
  ): Observable<OpportunityStakeholder> {
    return this.opportunitiesApi.addOpportunityStakeholder({ id: opportunityId, body });
  }

  updateStakeholder(
    opportunityId: string,
    stakeholderId: string,
    body: OpportunityStakeholderUpsertRequest,
  ): Observable<OpportunityStakeholder> {
    return this.opportunitiesApi.updateOpportunityStakeholder({
      id: opportunityId,
      stakeholderId,
      body,
    });
  }

  removeStakeholder(opportunityId: string, stakeholderId: string): Observable<void> {
    return this.opportunitiesApi.removeOpportunityStakeholder({
      id: opportunityId,
      stakeholderId,
    });
  }

  getById(id: string): Observable<OpportunityDto> {
    return this.http.get<OpportunityDto>(this.url(`/api/v1/opportunities/${id}`));
  }

  getByIdSilently(id: string): Observable<OpportunityDto> {
    return this.http.get<OpportunityDto>(this.url(`/api/v1/opportunities/${id}`), {
      context: new HttpContext().set(SUPPRESS_ERROR_TOAST, true),
    });
  }

  create(body: OpportunityUpsertRequest): Observable<OpportunityDto> {
    return this.http.post<OpportunityDto>(this.url('/api/v1/opportunities'), body);
  }

  update(id: string, body: OpportunityUpsertRequest): Observable<OpportunityDto> {
    return this.http.put<OpportunityDto>(this.url(`/api/v1/opportunities/${id}`), body);
  }

  stages(): Observable<readonly OpportunityStageDto[]> {
    return this.http.get<readonly OpportunityStageDto[]>(this.url('/api/v1/opportunity-stages'));
  }

  stageHistory(id: string): Observable<readonly OpportunityStageHistoryDto[]> {
    return this.http.get<readonly OpportunityStageHistoryDto[]>(
      this.url(`/api/v1/opportunities/${id}/stage-history`),
    );
  }

  moveStage(id: string, body: MoveOpportunityStageRequest): Observable<OpportunityDto> {
    return this.http.post<OpportunityDto>(this.url(`/api/v1/opportunities/${id}/move-stage`), body);
  }

  markWon(id: string, body: MarkOpportunityWonRequest): Observable<OpportunityDto> {
    return this.http.post<OpportunityDto>(this.url(`/api/v1/opportunities/${id}/mark-won`), body);
  }

  markLost(id: string, body: MarkOpportunityLostRequest): Observable<OpportunityDto> {
    return this.http.post<OpportunityDto>(this.url(`/api/v1/opportunities/${id}/mark-lost`), body);
  }

  reopen(id: string): Observable<OpportunityDto> {
    return this.http.post<OpportunityDto>(this.url(`/api/v1/opportunities/${id}/reopen`), {});
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(this.url(`/api/v1/opportunities/${id}`));
  }

  categories(activeOnly = false): Observable<readonly OpportunityCategoryDto[]> {
    return this.http.get<readonly OpportunityCategoryDto[]>(
      this.url('/api/v1/opportunity-categories'),
      { params: { activeOnly } },
    );
  }

  createCategory(body: OpportunityCategoryRequest): Observable<OpportunityCategoryDto> {
    return this.http.post<OpportunityCategoryDto>(this.url('/api/v1/opportunity-categories'), body);
  }

  updateCategory(id: string, body: OpportunityCategoryRequest): Observable<OpportunityCategoryDto> {
    return this.http.put<OpportunityCategoryDto>(
      this.url(`/api/v1/opportunity-categories/${id}`),
      body,
    );
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
