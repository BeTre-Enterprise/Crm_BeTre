import { inject, Injectable } from '@angular/core';
import { map, type Observable } from 'rxjs';

import { CommercialReasonsApiService } from '@core/api/generated/services/commercial-reasons-api.service';
import { CommercialSourcesApiService } from '@core/api/generated/services/commercial-sources-api.service';
import { OpportunitiesApiService } from '@core/api/generated/services/opportunities-api.service';
import { OpportunityStagesApiService } from '@core/api/generated/services/opportunity-stages-api.service';

import {
  orderCatalogItems,
  type ReferenceCatalogItem,
  type ReferenceCatalogSlug,
  type ReferenceCatalogUpsert,
} from '../models/reference-catalog.models';

/**
 * As mesmas seis operações para os cinco catálogos.
 *
 * Cada catálogo continua com o serviço gerado próprio — não há cliente HTTP paralelo aqui,
 * só o `switch` que escolhe qual chamar. É deliberado que ele seja explícito e chato: uma
 * camada genérica sobre os cinco esconderia justamente a diferença que importa, que é qual
 * tabela do banco a operação toca.
 */
@Injectable({ providedIn: 'root' })
export class ReferenceCatalogsService {
  private readonly sources = inject(CommercialSourcesApiService);
  private readonly reasons = inject(CommercialReasonsApiService);
  private readonly opportunities = inject(OpportunitiesApiService);
  private readonly stages = inject(OpportunityStagesApiService);

  list(
    slug: ReferenceCatalogSlug,
    activeOnly = false,
  ): Observable<readonly ReferenceCatalogItem[]> {
    const request = ((): Observable<readonly ReferenceCatalogItem[]> => {
      switch (slug) {
        case 'commercial-sources':
          return this.sources.listCommercialSources({ activeOnly });
        case 'opportunity-loss-reasons':
          return this.reasons.listOpportunityLossReasons({ activeOnly });
        case 'lead-disqualification-reasons':
          return this.reasons.listLeadDisqualificationReasons({ activeOnly });
        case 'opportunity-categories':
          return this.opportunities.listOpportunityCategories({ activeOnly });
        case 'opportunity-stages':
          return this.stages.listOpportunityStages({ activeOnly });
      }
    })();

    return request.pipe(map((items) => orderCatalogItems(items ?? [])));
  }

  create(
    slug: ReferenceCatalogSlug,
    value: ReferenceCatalogUpsert,
  ): Observable<ReferenceCatalogItem> {
    switch (slug) {
      case 'commercial-sources':
        return this.sources.createCommercialSource({ body: this.codedBody(value) });
      case 'opportunity-loss-reasons':
        return this.reasons.createOpportunityLossReason({ body: this.codedBody(value) });
      case 'lead-disqualification-reasons':
        return this.reasons.createLeadDisqualificationReason({ body: this.codedBody(value) });
      case 'opportunity-categories':
        return this.opportunities.createOpportunityCategory({
          body: { name: value.name, description: value.description, isActive: true },
        });
      case 'opportunity-stages':
        return this.stages.createOpportunityStage({
          body: {
            name: value.name,
            description: value.description,
            sortOrder: value.sortOrder ?? 0,
            isActive: true,
          },
        });
    }
  }

  /**
   * Alterar nunca muda ativação.
   *
   * Ativar e inativar têm caminho próprio, e é o que a auditoria registra como tal. Se o
   * `PUT` também alternasse o estado, "quem tirou esta etapa do ar?" seria respondido com
   * um registro de edição — a metade útil da informação ficaria de fora.
   */
  update(
    slug: ReferenceCatalogSlug,
    item: ReferenceCatalogItem,
    value: ReferenceCatalogUpsert,
  ): Observable<ReferenceCatalogItem> {
    switch (slug) {
      case 'commercial-sources':
        return this.sources.updateCommercialSource({ id: item.id, body: this.plainBody(value) });
      case 'opportunity-loss-reasons':
        return this.reasons.updateOpportunityLossReason({
          id: item.id,
          body: this.plainBody(value),
        });
      case 'lead-disqualification-reasons':
        return this.reasons.updateLeadDisqualificationReason({
          id: item.id,
          body: this.plainBody(value),
        });
      case 'opportunity-categories':
        return this.opportunities.updateOpportunityCategory({
          id: item.id,
          body: { name: value.name, description: value.description, isActive: item.isActive },
        });
      case 'opportunity-stages':
        return this.stages.updateOpportunityStage({
          id: item.id,
          body: {
            name: value.name,
            description: value.description,
            sortOrder: value.sortOrder ?? item.sortOrder ?? 0,
            isActive: item.isActive,
          },
        });
    }
  }

  activate(slug: ReferenceCatalogSlug, id: string): Observable<ReferenceCatalogItem> {
    switch (slug) {
      case 'commercial-sources':
        return this.sources.activateCommercialSource({ id });
      case 'opportunity-loss-reasons':
        return this.reasons.activateOpportunityLossReason({ id });
      case 'lead-disqualification-reasons':
        return this.reasons.activateLeadDisqualificationReason({ id });
      case 'opportunity-categories':
        return this.opportunities.activateOpportunityCategory({ id });
      case 'opportunity-stages':
        return this.stages.activateOpportunityStage({ id });
    }
  }

  deactivate(slug: ReferenceCatalogSlug, id: string): Observable<ReferenceCatalogItem> {
    switch (slug) {
      case 'commercial-sources':
        return this.sources.deactivateCommercialSource({ id });
      case 'opportunity-loss-reasons':
        return this.reasons.deactivateOpportunityLossReason({ id });
      case 'lead-disqualification-reasons':
        return this.reasons.deactivateLeadDisqualificationReason({ id });
      case 'opportunity-categories':
        return this.opportunities.deactivateOpportunityCategory({ id });
      case 'opportunity-stages':
        return this.stages.deactivateOpportunityStage({ id });
    }
  }

  /**
   * Exclui um cadastro de referência.
   *
   * O motivo é obrigatório na API: a linha some, e a auditoria fica sendo a resposta para
   * "por que isso não existe mais?" — o próprio registro não está mais lá para explicar.
   */
  remove(slug: ReferenceCatalogSlug, id: string, reason: string): Observable<void> {
    switch (slug) {
      case 'commercial-sources':
        return this.sources.deleteCommercialSource({ id, reason });
      case 'opportunity-loss-reasons':
        return this.reasons.deleteOpportunityLossReason({ id, reason });
      case 'lead-disqualification-reasons':
        return this.reasons.deleteLeadDisqualificationReason({ id, reason });
      case 'opportunity-categories':
        return this.opportunities.deleteOpportunityCategory({ id, reason });
      case 'opportunity-stages':
        return this.stages.deleteOpportunityStage({ id, reason });
    }
  }

  reorder(ids: readonly string[]): Observable<readonly ReferenceCatalogItem[]> {
    return this.stages
      .reorderOpportunityStages({ body: { stageIds: [...ids] } })
      .pipe(map((items) => orderCatalogItems(items ?? [])));
  }

  private codedBody(value: ReferenceCatalogUpsert) {
    return {
      code: value.code ?? '',
      name: value.name,
      description: value.description,
      sortOrder: value.sortOrder ?? 0,
    };
  }

  /** O código é imutável depois de criado: ele é a chave que o histórico usa. */
  private plainBody(value: ReferenceCatalogUpsert) {
    return {
      name: value.name,
      description: value.description,
      sortOrder: value.sortOrder ?? 0,
    };
  }
}
