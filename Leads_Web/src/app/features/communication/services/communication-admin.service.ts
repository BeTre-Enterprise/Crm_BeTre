import { inject, Injectable } from '@angular/core';
import type { Observable } from 'rxjs';

import {
  CommunicationAutomationsApiService,
  CommunicationTemplatesApiService,
  type AutomationRuleDto,
  type AutomationRuleUpsertRequest,
  type CommunicationDeliveryDto,
  type CommunicationTemplateCreateRequest,
  type CommunicationTemplateDto,
  type CommunicationTemplatePreviewDto,
  type CommunicationTemplateRevisionDto,
  type CommunicationTemplateRevisionRequest,
  type CommunicationTemplateUpdateRequest,
  type DeliveryStatus,
} from '@core/api/generated';

/**
 * Templates e automações de relacionamento.
 *
 * Os dois no mesmo serviço porque a tela de automação precisa saber de template o tempo todo:
 * uma regra não pode ser ligada sem template ativo, e o painel mostra qual template cada regra
 * usa. Separá-los obrigaria toda tela a injetar os dois.
 */
@Injectable({ providedIn: 'root' })
export class CommunicationAdminService {
  private readonly templates = inject(CommunicationTemplatesApiService);
  private readonly automations = inject(CommunicationAutomationsApiService);

  listTemplates(onlyActive?: boolean): Observable<CommunicationTemplateDto[]> {
    return this.templates.listCommunicationTemplates({ onlyActive });
  }

  getTemplate(id: string): Observable<CommunicationTemplateDto> {
    return this.templates.getCommunicationTemplate({ id });
  }

  revisions(id: string): Observable<CommunicationTemplateRevisionDto[]> {
    return this.templates.listCommunicationTemplateRevisions({ id });
  }

  createTemplate(body: CommunicationTemplateCreateRequest): Observable<CommunicationTemplateDto> {
    return this.templates.createCommunicationTemplate({ body });
  }

  updateTemplate(
    id: string,
    body: CommunicationTemplateUpdateRequest,
  ): Observable<CommunicationTemplateDto> {
    return this.templates.updateCommunicationTemplate({ id, body });
  }

  addRevision(
    id: string,
    body: CommunicationTemplateRevisionRequest,
  ): Observable<CommunicationTemplateDto> {
    return this.templates.addCommunicationTemplateRevision({ id, body });
  }

  /**
   * Renderiza com valores fictícios.
   *
   * Nenhum dado de contato real entra: os valores vão no corpo do pedido. E a falha volta
   * `200` com a lista do que faltou — é o resultado útil do preview, não um erro.
   */
  preview(id: string, values: Record<string, string>): Observable<CommunicationTemplatePreviewDto> {
    return this.templates.previewCommunicationTemplate({ id, body: { values } });
  }

  activateTemplate(id: string): Observable<CommunicationTemplateDto> {
    return this.templates.activateCommunicationTemplate({ id });
  }

  deactivateTemplate(id: string): Observable<CommunicationTemplateDto> {
    return this.templates.deactivateCommunicationTemplate({ id });
  }

  listRules(onlyActive?: boolean): Observable<AutomationRuleDto[]> {
    return this.automations.listCommunicationAutomations({ onlyActive });
  }

  createRule(body: AutomationRuleUpsertRequest): Observable<AutomationRuleDto> {
    return this.automations.createCommunicationAutomation({ body });
  }

  updateRule(id: string, body: AutomationRuleUpsertRequest): Observable<AutomationRuleDto> {
    return this.automations.updateCommunicationAutomation({ id, body });
  }

  activateRule(id: string): Observable<AutomationRuleDto> {
    return this.automations.activateCommunicationAutomation({ id });
  }

  deactivateRule(id: string): Observable<AutomationRuleDto> {
    return this.automations.deactivateCommunicationAutomation({ id });
  }

  deliveries(params: {
    ruleId?: string;
    status?: DeliveryStatus;
    take?: number;
  }): Observable<CommunicationDeliveryDto[]> {
    return this.automations.listCommunicationDeliveries(params);
  }

  /** Só chame quando o próprio registro trouxer `canRetry`. */
  retry(id: string): Observable<CommunicationDeliveryDto> {
    return this.automations.retryCommunicationDelivery({ id });
  }
}
