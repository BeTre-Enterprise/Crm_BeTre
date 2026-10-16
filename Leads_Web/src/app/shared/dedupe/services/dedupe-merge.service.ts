import { inject, Injectable } from '@angular/core';
import type { Observable } from 'rxjs';

import type { MergePreviewResult, MergeRequest, MergeResult } from '@core/api/generated';
import { ApiApiService } from '@core/api/generated';
import { CompaniesApiService } from '@core/api/generated/services/companies-api.service';
import { ContactsApiService } from '@core/api/generated/services/contacts-api.service';
import { LeadsApiService } from '@core/api/generated/services/leads-api.service';

import {
  DEFAULT_DEDUPE_MERGE_FIELD_STRATEGY,
  type DedupeEntityType,
  type DedupeFieldStrategies,
} from '../models/dedupe.models';

/**
 * O merge e o preview que o antecede, para as três entidades.
 *
 * O preview vive aqui, e não em cada página, para que as três telas mostrem o mesmo impacto
 * com as mesmas palavras. Merge é destrutivo e não tem desfazer: uma tela que explica melhor
 * que a outra é uma tela em que se erra menos, e isso não deveria depender de por onde a
 * pessoa entrou.
 */
@Injectable({ providedIn: 'root' })
export class DedupeMergeService {
  private readonly leads = inject(LeadsApiService);
  private readonly companies = inject(CompaniesApiService);
  private readonly contacts = inject(ContactsApiService);
  private readonly api = inject(ApiApiService);

  buildDefaultRequest(loserId: string): MergeRequest {
    return {
      loserId,
      fieldStrategy: DEFAULT_DEDUPE_MERGE_FIELD_STRATEGY,
    };
  }

  /**
   * O impacto, com as escolhas de campo que a pessoa fez ate agora.
   *
   * A estrategia vai junto de proposito: quem escolhe "usar o valor do duplicado" precisa
   * ver o resultado dessa escolha, e quem calcula o resultado e a API. O frontend estimar
   * isso seria manter uma segunda implementacao das regras de merge — e a primeira
   * divergencia entre as duas aparece como um valor que a tela prometeu e o merge nao
   * gravou.
   */
  preview(
    entityType: DedupeEntityType,
    winnerId: string,
    loserId: string,
    fieldStrategy?: DedupeFieldStrategies,
  ): Observable<MergePreviewResult> {
    const body: MergeRequest = {
      loserId,
      fieldStrategy: fieldStrategy ?? DEFAULT_DEDUPE_MERGE_FIELD_STRATEGY,
    };

    switch (entityType) {
      case 'Lead':
        return this.leads.previewLeadMerge({ winnerId, body });
      case 'Company':
        return this.companies.previewCompanyMerge({ winnerId, body });
      case 'Contact':
        return this.contacts.previewContactMerge({ winnerId, body });
    }
  }

  /**
   * Monta a requisição de merge com o token do preview revisado.
   *
   * Sem o token, confirmar depois de um tempo executaria sobre um estado que não é mais o que
   * a pessoa viu — e a API não teria como perceber.
   */
  buildConfirmedRequest(
    loserId: string,
    previewToken: string | null,
    fieldStrategy?: DedupeFieldStrategies,
  ): MergeRequest {
    return {
      loserId,
      fieldStrategy: fieldStrategy ?? DEFAULT_DEDUPE_MERGE_FIELD_STRATEGY,
      previewToken: previewToken ?? undefined,
    };
  }

  /** Executa o merge. Destrutivo do ponto de vista logico e sem desfazer. */
  merge(
    entityType: DedupeEntityType,
    winnerId: string,
    body: MergeRequest,
  ): Observable<MergeResult> {
    switch (entityType) {
      case 'Lead':
        return this.api.mergeLead({ winnerId, body });
      case 'Company':
        return this.api.mergeCompany({ winnerId, body });
      case 'Contact':
        return this.api.mergeContact({ winnerId, body });
    }
  }
}
