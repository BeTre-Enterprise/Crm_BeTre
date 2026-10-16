import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import type {
  ApiV1AdminLeadsGet$Params,
  DuplicateCandidatesResponse,
  LeadAdminDetails,
  LeadAdminUpsertRequest,
  LeadConversionResult,
  LeadConversionSuggestions,
  LeadConvertRequest,
  LeadPriority,
  LeadScoreExplanation,
  MergeRequest,
  MergeResult,
  PagedLeadAdminList,
} from '@core/api/generated';
import { ApiApiService, LeadsApiService } from '@core/api/generated';

@Injectable({ providedIn: 'root' })
export class LeadsService {
  private readonly api = inject(ApiApiService);
  private readonly leadsApi = inject(LeadsApiService);

  search(params: ApiV1AdminLeadsGet$Params): Observable<PagedLeadAdminList> {
    return this.api.apiV1AdminLeadsGet(this.cleanSearch(params));
  }

  getById(id: string, includeSensitive: boolean): Observable<LeadAdminDetails> {
    return this.api.apiV1AdminLeadsIdGet({ id, includeSensitive });
  }

  create(body: LeadAdminUpsertRequest): Observable<LeadAdminDetails> {
    return this.api.apiV1AdminLeadsPost({ body });
  }

  update(id: string, body: LeadAdminUpsertRequest): Observable<LeadAdminDetails> {
    return this.api.apiV1AdminLeadsIdPut({ id, body });
  }

  assignOwner(id: string, ownerUserId: string): Observable<LeadAdminDetails> {
    return this.api.apiV1AdminLeadsIdAssignOwnerPost({ id, body: { ownerUserId } });
  }

  markProcessed(id: string): Observable<LeadAdminDetails> {
    return this.api.apiV1AdminLeadsIdMarkProcessedPost({ id });
  }

  /**
   * O motivo classificado é obrigatório; o texto livre é detalhe.
   *
   * Descarte sem motivo classificado não chega a relatório, e a triagem existe justamente
   * para medir o que chega e não qualifica.
   */
  discard(
    id: string,
    disqualificationReasonId: string,
    reason: string | null,
  ): Observable<LeadAdminDetails> {
    return this.api.apiV1AdminLeadsIdDiscardPost({
      id,
      body: { disqualificationReasonId, reason },
    });
  }

  delete(id: string): Observable<void> {
    return this.api.apiV1AdminLeadsIdDelete({ id });
  }

  /**
   * Empresa e contato que a conversao deveria reaproveitar.
   *
   * Sem a sugestao, quem converte precisa lembrar de procurar a empresa antes — e quem nao
   * lembra cria a segunda.
   */
  conversionSuggestions(id: string): Observable<LeadConversionSuggestions> {
    return this.leadsApi.getLeadConversionSuggestions({ id });
  }

  /**
   * Converte o lead em empresa, contato e — quando fizer sentido — oportunidade.
   *
   * Substituiu `qualify`, que sempre abria oportunidade: nem todo lead qualificado tem
   * negocio, e forcar uma oportunidade para registrar o contato enche o pipeline de linhas
   * que nunca foram negocio.
   */
  convert(id: string, body: LeadConvertRequest): Observable<LeadConversionResult> {
    return this.leadsApi.convertLead({ id, body });
  }

  /**
   * Prioridade tem endereco proprio de proposito: ela e uma decisao de uma pessoa, e
   * mandar o lead inteiro de volta num PUT sobrescreveria o que outra pessoa mudou no
   * meio tempo — inclusive dados de captura que ninguem deveria reescrever daqui.
   */
  setPriority(id: string, priority: LeadPriority): Observable<LeadAdminDetails> {
    return this.leadsApi.setLeadPriority({ id, body: { priority } });
  }

  explainScore(id: string): Observable<LeadScoreExplanation> {
    return this.leadsApi.explainLeadScore({ id });
  }

  duplicates(leadId: string): Observable<DuplicateCandidatesResponse> {
    return this.api.getLeadDuplicates({ leadId });
  }

  merge(winnerId: string, body: MergeRequest): Observable<MergeResult> {
    return this.api.mergeLead({ winnerId, body });
  }

  private cleanSearch(params: ApiV1AdminLeadsGet$Params): ApiV1AdminLeadsGet$Params {
    return {
      ...params,
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 20,
      status: params.status || undefined,
      from: params.from || undefined,
      to: params.to || undefined,
      source: params.source || undefined,
      service: params.service || undefined,
      company: params.company || undefined,
      ownerId: params.ownerId || undefined,
      unassigned: params.unassigned || undefined,
      priority: params.priority || undefined,
      minScore: params.minScore || undefined,
      staleForDays: params.staleForDays || undefined,

      // A fila abre pela prioridade, nao pela data de entrada: a API desempata por score e
      // depois por chegada, entao o topo e o que precisa de alguem hoje.
      sortBy: params.sortBy || 'priority',
      sortDir: params.sortDir || 'desc',
    };
  }
}
