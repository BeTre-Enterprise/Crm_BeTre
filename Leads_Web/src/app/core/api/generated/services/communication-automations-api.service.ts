/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { activateCommunicationAutomation } from '../fn/communication-automations/activate-communication-automation';
import { ActivateCommunicationAutomation$Params } from '../fn/communication-automations/activate-communication-automation';
import { AutomationRuleDto } from '../models/automation-rule-dto';
import { CommunicationDeliveryDto } from '../models/communication-delivery-dto';
import { createCommunicationAutomation } from '../fn/communication-automations/create-communication-automation';
import { CreateCommunicationAutomation$Params } from '../fn/communication-automations/create-communication-automation';
import { deactivateCommunicationAutomation } from '../fn/communication-automations/deactivate-communication-automation';
import { DeactivateCommunicationAutomation$Params } from '../fn/communication-automations/deactivate-communication-automation';
import { getCommunicationAutomation } from '../fn/communication-automations/get-communication-automation';
import { GetCommunicationAutomation$Params } from '../fn/communication-automations/get-communication-automation';
import { listCommunicationAutomations } from '../fn/communication-automations/list-communication-automations';
import { ListCommunicationAutomations$Params } from '../fn/communication-automations/list-communication-automations';
import { listCommunicationDeliveries } from '../fn/communication-automations/list-communication-deliveries';
import { ListCommunicationDeliveries$Params } from '../fn/communication-automations/list-communication-deliveries';
import { retryCommunicationDelivery } from '../fn/communication-automations/retry-communication-delivery';
import { RetryCommunicationDelivery$Params } from '../fn/communication-automations/retry-communication-delivery';
import { updateCommunicationAutomation } from '../fn/communication-automations/update-communication-automation';
import { UpdateCommunicationAutomation$Params } from '../fn/communication-automations/update-communication-automation';

@Injectable({ providedIn: 'root' })
export class CommunicationAutomationsApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listCommunicationAutomations()` */
  static readonly ListCommunicationAutomationsPath = '/api/v1/communication-automations';

  /**
   * List relationship automation rules.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listCommunicationAutomations()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationAutomations$Response(params?: ListCommunicationAutomations$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<AutomationRuleDto>>> {
    const obs = listCommunicationAutomations(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List relationship automation rules.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listCommunicationAutomations$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationAutomations(params?: ListCommunicationAutomations$Params, context?: HttpContext): Observable<Array<AutomationRuleDto>> {
    const resp = this.listCommunicationAutomations$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<AutomationRuleDto>>): Array<AutomationRuleDto> => r.body)
    );
  }

  /** Path part for operation `createCommunicationAutomation()` */
  static readonly CreateCommunicationAutomationPath = '/api/v1/communication-automations';

  /**
   * Create an automation rule.
   *
   * A regra nasce desligada. Uma regra que nascesse ligada comecaria a mandar mensagem
   * antes de alguem conferir qual template ela usa, e o custo de errar aqui nao e um
   * registro errado no banco: e uma mensagem na caixa de entrada de um cliente.
   *
   * O template precisa ter finalidade de relacionamento comercial. Com template
   * transacional a regra passaria por cima do opt-out, porque o portao libera transacional
   * para quem nunca respondeu — exatamente quem uma felicitacao nao deveria alcancar.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createCommunicationAutomation()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createCommunicationAutomation$Response(params: CreateCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
    const obs = createCommunicationAutomation(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create an automation rule.
   *
   * A regra nasce desligada. Uma regra que nascesse ligada comecaria a mandar mensagem
   * antes de alguem conferir qual template ela usa, e o custo de errar aqui nao e um
   * registro errado no banco: e uma mensagem na caixa de entrada de um cliente.
   *
   * O template precisa ter finalidade de relacionamento comercial. Com template
   * transacional a regra passaria por cima do opt-out, porque o portao libera transacional
   * para quem nunca respondeu — exatamente quem uma felicitacao nao deveria alcancar.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createCommunicationAutomation$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createCommunicationAutomation(params: CreateCommunicationAutomation$Params, context?: HttpContext): Observable<AutomationRuleDto> {
    const resp = this.createCommunicationAutomation$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AutomationRuleDto>): AutomationRuleDto => r.body)
    );
  }

  /** Path part for operation `getCommunicationAutomation()` */
  static readonly GetCommunicationAutomationPath = '/api/v1/communication-automations/{id}';

  /**
   * Get an automation rule.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCommunicationAutomation()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommunicationAutomation$Response(params: GetCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
    const obs = getCommunicationAutomation(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get an automation rule.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCommunicationAutomation$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommunicationAutomation(params: GetCommunicationAutomation$Params, context?: HttpContext): Observable<AutomationRuleDto> {
    const resp = this.getCommunicationAutomation$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AutomationRuleDto>): AutomationRuleDto => r.body)
    );
  }

  /** Path part for operation `updateCommunicationAutomation()` */
  static readonly UpdateCommunicationAutomationPath = '/api/v1/communication-automations/{id}';

  /**
   * Update an automation rule.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateCommunicationAutomation()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateCommunicationAutomation$Response(params: UpdateCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
    const obs = updateCommunicationAutomation(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update an automation rule.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateCommunicationAutomation$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateCommunicationAutomation(params: UpdateCommunicationAutomation$Params, context?: HttpContext): Observable<AutomationRuleDto> {
    const resp = this.updateCommunicationAutomation$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AutomationRuleDto>): AutomationRuleDto => r.body)
    );
  }

  /** Path part for operation `activateCommunicationAutomation()` */
  static readonly ActivateCommunicationAutomationPath = '/api/v1/communication-automations/{id}/activate';

  /**
   * Turn an automation rule on.
   *
   * Recusa quando o template esta inativo ou quando ele usa variavel que a automacao nao
   * sabe preencher. Sem essas duas checagens, a regra rodaria todo dia, pularia tudo e nao
   * avisaria ninguem — o pior dos dois mundos, porque parece que esta funcionando.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `activateCommunicationAutomation()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateCommunicationAutomation$Response(params: ActivateCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
    const obs = activateCommunicationAutomation(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Turn an automation rule on.
   *
   * Recusa quando o template esta inativo ou quando ele usa variavel que a automacao nao
   * sabe preencher. Sem essas duas checagens, a regra rodaria todo dia, pularia tudo e nao
   * avisaria ninguem — o pior dos dois mundos, porque parece que esta funcionando.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `activateCommunicationAutomation$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateCommunicationAutomation(params: ActivateCommunicationAutomation$Params, context?: HttpContext): Observable<AutomationRuleDto> {
    const resp = this.activateCommunicationAutomation$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AutomationRuleDto>): AutomationRuleDto => r.body)
    );
  }

  /** Path part for operation `deactivateCommunicationAutomation()` */
  static readonly DeactivateCommunicationAutomationPath = '/api/v1/communication-automations/{id}/deactivate';

  /**
   * Turn an automation rule off.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateCommunicationAutomation()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateCommunicationAutomation$Response(params: DeactivateCommunicationAutomation$Params, context?: HttpContext): Observable<StrictHttpResponse<AutomationRuleDto>> {
    const obs = deactivateCommunicationAutomation(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Turn an automation rule off.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateCommunicationAutomation$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateCommunicationAutomation(params: DeactivateCommunicationAutomation$Params, context?: HttpContext): Observable<AutomationRuleDto> {
    const resp = this.deactivateCommunicationAutomation$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<AutomationRuleDto>): AutomationRuleDto => r.body)
    );
  }

  /** Path part for operation `listCommunicationDeliveries()` */
  static readonly ListCommunicationDeliveriesPath = '/api/v1/communication-deliveries';

  /**
   * Delivery history.
   *
   * Sem corpo e sem endereco. O corpo esta na revisao do template, referenciada por numero;
   * o endereco esta no contato. Copiar os dois para ca criaria uma segunda base de dado
   * pessoal, com retencao propria e sem finalidade que a justifique.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listCommunicationDeliveries()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationDeliveries$Response(params?: ListCommunicationDeliveries$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationDeliveryDto>>> {
    const obs = listCommunicationDeliveries(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Delivery history.
   *
   * Sem corpo e sem endereco. O corpo esta na revisao do template, referenciada por numero;
   * o endereco esta no contato. Copiar os dois para ca criaria uma segunda base de dado
   * pessoal, com retencao propria e sem finalidade que a justifique.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listCommunicationDeliveries$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationDeliveries(params?: ListCommunicationDeliveries$Params, context?: HttpContext): Observable<Array<CommunicationDeliveryDto>> {
    const resp = this.listCommunicationDeliveries$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<CommunicationDeliveryDto>>): Array<CommunicationDeliveryDto> => r.body)
    );
  }

  /** Path part for operation `retryCommunicationDelivery()` */
  static readonly RetryCommunicationDeliveryPath = '/api/v1/communication-deliveries/{id}/retry';

  /**
   * Retry a failed delivery.
   *
   * So quando o proprio registro diz que e seguro: falha transitoria, dentro do limite de
   * tentativas, e nunca um envio ja entregue — o custo de um retry indevido e a segunda
   * mensagem identica na caixa do cliente. Use `canRetry` do proprio registro para decidir
   * se a acao deve ser oferecida.
   *
   * A preferencia e conferida de novo, porque entre a falha e o retry a pessoa pode ter
   * pedido para sair.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `retryCommunicationDelivery()` instead.
   *
   * This method doesn't expect any request body.
   */
  retryCommunicationDelivery$Response(params: RetryCommunicationDelivery$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationDeliveryDto>> {
    const obs = retryCommunicationDelivery(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Retry a failed delivery.
   *
   * So quando o proprio registro diz que e seguro: falha transitoria, dentro do limite de
   * tentativas, e nunca um envio ja entregue — o custo de um retry indevido e a segunda
   * mensagem identica na caixa do cliente. Use `canRetry` do proprio registro para decidir
   * se a acao deve ser oferecida.
   *
   * A preferencia e conferida de novo, porque entre a falha e o retry a pessoa pode ter
   * pedido para sair.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `retryCommunicationDelivery$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  retryCommunicationDelivery(params: RetryCommunicationDelivery$Params, context?: HttpContext): Observable<CommunicationDeliveryDto> {
    const resp = this.retryCommunicationDelivery$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationDeliveryDto>): CommunicationDeliveryDto => r.body)
    );
  }

}
