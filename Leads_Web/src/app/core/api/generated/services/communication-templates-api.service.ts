/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { activateCommunicationTemplate } from '../fn/communication-templates/activate-communication-template';
import { ActivateCommunicationTemplate$Params } from '../fn/communication-templates/activate-communication-template';
import { addCommunicationTemplateRevision } from '../fn/communication-templates/add-communication-template-revision';
import { AddCommunicationTemplateRevision$Params } from '../fn/communication-templates/add-communication-template-revision';
import { CommunicationTemplateDto } from '../models/communication-template-dto';
import { CommunicationTemplatePreviewDto } from '../models/communication-template-preview-dto';
import { CommunicationTemplateRevisionDto } from '../models/communication-template-revision-dto';
import { createCommunicationTemplate } from '../fn/communication-templates/create-communication-template';
import { CreateCommunicationTemplate$Params } from '../fn/communication-templates/create-communication-template';
import { deactivateCommunicationTemplate } from '../fn/communication-templates/deactivate-communication-template';
import { DeactivateCommunicationTemplate$Params } from '../fn/communication-templates/deactivate-communication-template';
import { getCommunicationTemplate } from '../fn/communication-templates/get-communication-template';
import { GetCommunicationTemplate$Params } from '../fn/communication-templates/get-communication-template';
import { listCommunicationTemplateRevisions } from '../fn/communication-templates/list-communication-template-revisions';
import { ListCommunicationTemplateRevisions$Params } from '../fn/communication-templates/list-communication-template-revisions';
import { listCommunicationTemplates } from '../fn/communication-templates/list-communication-templates';
import { ListCommunicationTemplates$Params } from '../fn/communication-templates/list-communication-templates';
import { previewCommunicationTemplate } from '../fn/communication-templates/preview-communication-template';
import { PreviewCommunicationTemplate$Params } from '../fn/communication-templates/preview-communication-template';
import { updateCommunicationTemplate } from '../fn/communication-templates/update-communication-template';
import { UpdateCommunicationTemplate$Params } from '../fn/communication-templates/update-communication-template';

@Injectable({ providedIn: 'root' })
export class CommunicationTemplatesApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listCommunicationTemplates()` */
  static readonly ListCommunicationTemplatesPath = '/api/v1/communication-templates';

  /**
   * List communication templates.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listCommunicationTemplates()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationTemplates$Response(params?: ListCommunicationTemplates$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationTemplateDto>>> {
    const obs = listCommunicationTemplates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List communication templates.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listCommunicationTemplates$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationTemplates(params?: ListCommunicationTemplates$Params, context?: HttpContext): Observable<Array<CommunicationTemplateDto>> {
    const resp = this.listCommunicationTemplates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<CommunicationTemplateDto>>): Array<CommunicationTemplateDto> => r.body)
    );
  }

  /** Path part for operation `createCommunicationTemplate()` */
  static readonly CreateCommunicationTemplatePath = '/api/v1/communication-templates';

  /**
   * Create a communication template.
   *
   * O template nasce inativo. Entre escrever o texto e conferir o preview existe um
   * intervalo, e nesse intervalo um scheduler nao deveria encontrar o template pronto
   * para usar.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `createCommunicationTemplate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createCommunicationTemplate$Response(params: CreateCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplateDto>> {
    const obs = createCommunicationTemplate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Create a communication template.
   *
   * O template nasce inativo. Entre escrever o texto e conferir o preview existe um
   * intervalo, e nesse intervalo um scheduler nao deveria encontrar o template pronto
   * para usar.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `createCommunicationTemplate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  createCommunicationTemplate(params: CreateCommunicationTemplate$Params, context?: HttpContext): Observable<CommunicationTemplateDto> {
    const resp = this.createCommunicationTemplate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationTemplateDto>): CommunicationTemplateDto => r.body)
    );
  }

  /** Path part for operation `getCommunicationTemplate()` */
  static readonly GetCommunicationTemplatePath = '/api/v1/communication-templates/{id}';

  /**
   * Get a communication template.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `getCommunicationTemplate()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommunicationTemplate$Response(params: GetCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplateDto>> {
    const obs = getCommunicationTemplate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Get a communication template.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `getCommunicationTemplate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  getCommunicationTemplate(params: GetCommunicationTemplate$Params, context?: HttpContext): Observable<CommunicationTemplateDto> {
    const resp = this.getCommunicationTemplate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationTemplateDto>): CommunicationTemplateDto => r.body)
    );
  }

  /** Path part for operation `updateCommunicationTemplate()` */
  static readonly UpdateCommunicationTemplatePath = '/api/v1/communication-templates/{id}';

  /**
   * Update template identity.
   *
   * Nome, categoria, canal e finalidade. O codigo nao muda: e o que as automacoes
   * referenciam, e renomea-lo quebraria a referencia em silencio.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateCommunicationTemplate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateCommunicationTemplate$Response(params: UpdateCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplateDto>> {
    const obs = updateCommunicationTemplate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update template identity.
   *
   * Nome, categoria, canal e finalidade. O codigo nao muda: e o que as automacoes
   * referenciam, e renomea-lo quebraria a referencia em silencio.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateCommunicationTemplate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateCommunicationTemplate(params: UpdateCommunicationTemplate$Params, context?: HttpContext): Observable<CommunicationTemplateDto> {
    const resp = this.updateCommunicationTemplate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationTemplateDto>): CommunicationTemplateDto => r.body)
    );
  }

  /** Path part for operation `listCommunicationTemplateRevisions()` */
  static readonly ListCommunicationTemplateRevisionsPath = '/api/v1/communication-templates/{id}/revisions';

  /**
   * List template revisions.
   *
   * Da mais nova para a mais velha. Nao depende de o template estar ativo: a pergunta
   * sobre o passado nao muda de resposta porque alguem parou de mandar.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listCommunicationTemplateRevisions()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationTemplateRevisions$Response(params: ListCommunicationTemplateRevisions$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<CommunicationTemplateRevisionDto>>> {
    const obs = listCommunicationTemplateRevisions(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * List template revisions.
   *
   * Da mais nova para a mais velha. Nao depende de o template estar ativo: a pergunta
   * sobre o passado nao muda de resposta porque alguem parou de mandar.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listCommunicationTemplateRevisions$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCommunicationTemplateRevisions(params: ListCommunicationTemplateRevisions$Params, context?: HttpContext): Observable<Array<CommunicationTemplateRevisionDto>> {
    const resp = this.listCommunicationTemplateRevisions$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<CommunicationTemplateRevisionDto>>): Array<CommunicationTemplateRevisionDto> => r.body)
    );
  }

  /** Path part for operation `addCommunicationTemplateRevision()` */
  static readonly AddCommunicationTemplateRevisionPath = '/api/v1/communication-templates/{id}/revisions';

  /**
   * Add a template revision.
   *
   * Grava conteudo novo. A revisao anterior fica: um envio guarda o numero da revisao
   * que usou, e se a revisao pudesse ser editada, "o que foi enviado em maio" mudaria
   * toda vez que alguem corrigisse uma virgula.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `addCommunicationTemplateRevision()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  addCommunicationTemplateRevision$Response(params: AddCommunicationTemplateRevision$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplateDto>> {
    const obs = addCommunicationTemplateRevision(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Add a template revision.
   *
   * Grava conteudo novo. A revisao anterior fica: um envio guarda o numero da revisao
   * que usou, e se a revisao pudesse ser editada, "o que foi enviado em maio" mudaria
   * toda vez que alguem corrigisse uma virgula.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `addCommunicationTemplateRevision$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  addCommunicationTemplateRevision(params: AddCommunicationTemplateRevision$Params, context?: HttpContext): Observable<CommunicationTemplateDto> {
    const resp = this.addCommunicationTemplateRevision$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationTemplateDto>): CommunicationTemplateDto => r.body)
    );
  }

  /** Path part for operation `previewCommunicationTemplate()` */
  static readonly PreviewCommunicationTemplatePath = '/api/v1/communication-templates/{id}/preview';

  /**
   * Preview the current revision.
   *
   * Renderiza com os valores enviados no corpo. Nenhum dado de contato real entra aqui:
   * um preview que buscasse "um contato qualquer" para ficar mais parecido seria um
   * caminho de leitura de PII sem finalidade, aberto para todo perfil que le template.
   *
   * Falta de variavel volta `200` com a lista do que faltou, e nao `400`. "Faltou o nome
   * do contato" e o resultado util do preview, e um erro generico de formulario
   * esconderia exatamente o que quem escreve o template precisa ver antes de ativar.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `previewCommunicationTemplate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  previewCommunicationTemplate$Response(params: PreviewCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplatePreviewDto>> {
    const obs = previewCommunicationTemplate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Preview the current revision.
   *
   * Renderiza com os valores enviados no corpo. Nenhum dado de contato real entra aqui:
   * um preview que buscasse "um contato qualquer" para ficar mais parecido seria um
   * caminho de leitura de PII sem finalidade, aberto para todo perfil que le template.
   *
   * Falta de variavel volta `200` com a lista do que faltou, e nao `400`. "Faltou o nome
   * do contato" e o resultado util do preview, e um erro generico de formulario
   * esconderia exatamente o que quem escreve o template precisa ver antes de ativar.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `previewCommunicationTemplate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  previewCommunicationTemplate(params: PreviewCommunicationTemplate$Params, context?: HttpContext): Observable<CommunicationTemplatePreviewDto> {
    const resp = this.previewCommunicationTemplate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationTemplatePreviewDto>): CommunicationTemplatePreviewDto => r.body)
    );
  }

  /** Path part for operation `activateCommunicationTemplate()` */
  static readonly ActivateCommunicationTemplatePath = '/api/v1/communication-templates/{id}/activate';

  /**
   * Activate a communication template.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `activateCommunicationTemplate()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateCommunicationTemplate$Response(params: ActivateCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplateDto>> {
    const obs = activateCommunicationTemplate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Activate a communication template.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `activateCommunicationTemplate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  activateCommunicationTemplate(params: ActivateCommunicationTemplate$Params, context?: HttpContext): Observable<CommunicationTemplateDto> {
    const resp = this.activateCommunicationTemplate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationTemplateDto>): CommunicationTemplateDto => r.body)
    );
  }

  /** Path part for operation `deactivateCommunicationTemplate()` */
  static readonly DeactivateCommunicationTemplatePath = '/api/v1/communication-templates/{id}/deactivate';

  /**
   * Deactivate a communication template.
   *
   * Tira de circulacao sem apagar. Automacao nova nao encontra template inativo; envio
   * antigo continua apontando para a revisao que usou.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateCommunicationTemplate()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateCommunicationTemplate$Response(params: DeactivateCommunicationTemplate$Params, context?: HttpContext): Observable<StrictHttpResponse<CommunicationTemplateDto>> {
    const obs = deactivateCommunicationTemplate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate a communication template.
   *
   * Tira de circulacao sem apagar. Automacao nova nao encontra template inativo; envio
   * antigo continua apontando para a revisao que usou.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateCommunicationTemplate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateCommunicationTemplate(params: DeactivateCommunicationTemplate$Params, context?: HttpContext): Observable<CommunicationTemplateDto> {
    const resp = this.deactivateCommunicationTemplate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<CommunicationTemplateDto>): CommunicationTemplateDto => r.body)
    );
  }

}
