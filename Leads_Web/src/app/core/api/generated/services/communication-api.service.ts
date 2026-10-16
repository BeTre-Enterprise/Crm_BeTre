/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { canSendCommunication } from '../fn/communication/can-send-communication';
import { CanSendCommunication$Params } from '../fn/communication/can-send-communication';
import { CommunicationDecisionDto } from '../models/communication-decision-dto';
import { CommunicationPreferenceChangeDto } from '../models/communication-preference-change-dto';
import { CommunicationPreferenceDto } from '../models/communication-preference-dto';
import { communicationPreferenceHistory } from '../fn/communication/communication-preference-history';
import { CommunicationPreferenceHistory$Params } from '../fn/communication/communication-preference-history';
import { listCommunicationPreferences } from '../fn/communication/list-communication-preferences';
import { ListCommunicationPreferences$Params } from '../fn/communication/list-communication-preferences';
import { recordCommunicationPreference } from '../fn/communication/record-communication-preference';
import { RecordCommunicationPreference$Params } from '../fn/communication/record-communication-preference';

@Injectable({ providedIn: 'root' })
export class CommunicationApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listCommunicationPreferences()` */
  static readonly ListCommunicationPreferencesPath = '/api/v1/contacts/{contactId}/communication-preferences';

  /**
   * Communication preferences of a contact.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listCommunicationPreferences()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationPreferences$Response(params: ListCommunicationPreferences$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationPreferenceDto>>> {
    const obs = listCommunicationPreferences(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Communication preferences of a contact.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listCommunicationPreferences$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationPreferences(params: ListCommunicationPreferences$Params, context?: HttpContext): Observable<Array<CommunicationPreferenceDto>> {
    const resp = this.listCommunicationPreferences$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<CommunicationPreferenceDto>>): Array<CommunicationPreferenceDto> => r.body)
    );
  }

  /** Path part for operation `recordCommunicationPreference()` */
  static readonly RecordCommunicationPreferencePath = '/api/v1/contacts/{contactId}/communication-preferences';

  /**
   * Record a communication preference.
   *
   * **Idempotente.** Repetir o mesmo estado devolve `200` sem duplicar evidencia: um pedido
   * de opt-out chega duas vezes com facilidade — o cliente clicou duas vezes, o cliente de
   * e-mail pre-carregou o link, a integracao repetiu o webhook —, e nenhum desses casos pode
   * virar erro na cara de quem pediu para sair.
   *
   * Toda mudanca escreve uma linha imutavel no historico e um registro de auditoria.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `recordCommunicationPreference()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  recordCommunicationPreference$Response(params: RecordCommunicationPreference$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationPreferenceDto>> {
    const obs = recordCommunicationPreference(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Record a communication preference.
   *
   * **Idempotente.** Repetir o mesmo estado devolve `200` sem duplicar evidencia: um pedido
   * de opt-out chega duas vezes com facilidade — o cliente clicou duas vezes, o cliente de
   * e-mail pre-carregou o link, a integracao repetiu o webhook —, e nenhum desses casos pode
   * virar erro na cara de quem pediu para sair.
   *
   * Toda mudanca escreve uma linha imutavel no historico e um registro de auditoria.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `recordCommunicationPreference$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  recordCommunicationPreference(params: RecordCommunicationPreference$Params, context?: HttpContext): Observable<CommunicationPreferenceDto> {
    const resp = this.recordCommunicationPreference$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationPreferenceDto>): CommunicationPreferenceDto => r.body)
    );
  }

  /** Path part for operation `communicationPreferenceHistory()` */
  static readonly CommunicationPreferenceHistoryPath = '/api/v1/contacts/{contactId}/communication-preferences/history';

  /**
   * Immutable history of preference changes.
   *
   * Nenhuma linha e editada ou apagada. Um historico que pode ser corrigido nao prova nada,
   * e a pergunta que se faz olhando isto e "quando ela pediu para sair, e o que aconteceu
   * entre uma coisa e outra".
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `communicationPreferenceHistory()` instead.
   *
   * This method doesn't expect any request body.
   */
  communicationPreferenceHistory$Response(params: CommunicationPreferenceHistory$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationPreferenceChangeDto>>> {
    const obs = communicationPreferenceHistory(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Immutable history of preference changes.
   *
   * Nenhuma linha e editada ou apagada. Um historico que pode ser corrigido nao prova nada,
   * e a pergunta que se faz olhando isto e "quando ela pediu para sair, e o que aconteceu
   * entre uma coisa e outra".
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `communicationPreferenceHistory$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  communicationPreferenceHistory(params: CommunicationPreferenceHistory$Params, context?: HttpContext): Observable<Array<CommunicationPreferenceChangeDto>> {
    const resp = this.communicationPreferenceHistory$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<CommunicationPreferenceChangeDto>>): Array<CommunicationPreferenceChangeDto> => r.body)
    );
  }

  /** Path part for operation `canSendCommunication()` */
  static readonly CanSendCommunicationPath = '/api/v1/contacts/{contactId}/communication-preferences/can-send';

  /**
   * May a message be sent?.
   *
   * **O unico ponto que decide se uma mensagem pode sair.** Qualquer automacao futura passa
   * por aqui: uma segunda regra escrita dentro de um servico de envio discordaria desta no
   * primeiro caso de borda, e o caso de borda e alguem recebendo mensagem depois de ter
   * pedido para parar.
   *
   * A hierarquia das negativas: bloqueio de canal vence tudo, inclusive o transacional;
   * opt-out vence a comunicacao comercial mas nao a transacional; ausencia de resposta
   * permite o transacional e recusa o comercial — **ausencia nao e consentimento**.
   *
   * A resposta diz **por que** quando e nao: quem operou a campanha precisa saber se a
   * pessoa pediu para sair, se ninguem perguntou, ou se o endereco esta bloqueado, e as tres
   * pedem acoes diferentes.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `canSendCommunication()` instead.
   *
   * This method doesn't expect any request body.
   */
  canSendCommunication$Response(params: CanSendCommunication$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationDecisionDto>> {
    const obs = canSendCommunication(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * May a message be sent?.
   *
   * **O unico ponto que decide se uma mensagem pode sair.** Qualquer automacao futura passa
   * por aqui: uma segunda regra escrita dentro de um servico de envio discordaria desta no
   * primeiro caso de borda, e o caso de borda e alguem recebendo mensagem depois de ter
   * pedido para parar.
   *
   * A hierarquia das negativas: bloqueio de canal vence tudo, inclusive o transacional;
   * opt-out vence a comunicacao comercial mas nao a transacional; ausencia de resposta
   * permite o transacional e recusa o comercial — **ausencia nao e consentimento**.
   *
   * A resposta diz **por que** quando e nao: quem operou a campanha precisa saber se a
   * pessoa pediu para sair, se ninguem perguntou, ou se o endereco esta bloqueado, e as tres
   * pedem acoes diferentes.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `canSendCommunication$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  canSendCommunication(params: CanSendCommunication$Params, context?: HttpContext): Observable<CommunicationDecisionDto> {
    const resp = this.canSendCommunication$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationDecisionDto>): CommunicationDecisionDto => r.body)
    );
  }

}
