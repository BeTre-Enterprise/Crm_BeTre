/* eslint-disable */

import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import { BaseService } from '../base-service';
import { ApiConfiguration } from '../api-configuration';
import { StrictHttpResponse } from '../strict-http-response';

import { addCompanyImportantDate } from '../fn/important-dates/add-company-important-date';
import { AddCompanyImportantDate$Params } from '../fn/important-dates/add-company-important-date';
import { addContactImportantDate } from '../fn/important-dates/add-contact-important-date';
import { AddContactImportantDate$Params } from '../fn/important-dates/add-contact-important-date';
import { deactivateImportantDate } from '../fn/important-dates/deactivate-important-date';
import { DeactivateImportantDate$Params } from '../fn/important-dates/deactivate-important-date';
import { ImportantDateDto } from '../models/important-date-dto';
import { listCompanyImportantDates } from '../fn/important-dates/list-company-important-dates';
import { ListCompanyImportantDates$Params } from '../fn/important-dates/list-company-important-dates';
import { listContactImportantDates } from '../fn/important-dates/list-contact-important-dates';
import { ListContactImportantDates$Params } from '../fn/important-dates/list-contact-important-dates';
import { reactivateImportantDate } from '../fn/important-dates/reactivate-important-date';
import { ReactivateImportantDate$Params } from '../fn/important-dates/reactivate-important-date';
import { updateImportantDate } from '../fn/important-dates/update-important-date';
import { UpdateImportantDate$Params } from '../fn/important-dates/update-important-date';

@Injectable({ providedIn: 'root' })
export class ImportantDatesApiService extends BaseService {
  constructor(config: ApiConfiguration, http: HttpClient) {
    super(config, http);
  }

  /** Path part for operation `listContactImportantDates()` */
  static readonly ListContactImportantDatesPath = '/api/v1/contacts/{contactId}/important-dates';

  /**
   * Important dates of a contact.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listContactImportantDates()` instead.
   *
   * This method doesn't expect any request body.
   */
  listContactImportantDates$Response(params: ListContactImportantDates$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<ImportantDateDto>>> {
    const obs = listContactImportantDates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Important dates of a contact.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listContactImportantDates$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listContactImportantDates(params: ListContactImportantDates$Params, context?: HttpContext): Observable<Array<ImportantDateDto>> {
    const resp = this.listContactImportantDates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<ImportantDateDto>>): Array<ImportantDateDto> => r.body)
    );
  }

  /** Path part for operation `addContactImportantDate()` */
  static readonly AddContactImportantDatePath = '/api/v1/contacts/{contactId}/important-dates';

  /**
   * Add an important date to a contact.
   *
   * Guardar a data nao autoriza comunicacao: saber que hoje e o aniversario de alguem e uma
   * coisa, poder escrever para essa pessoa e outra, e quem responde a segunda sao as
   * preferencias de comunicacao.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `addContactImportantDate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  addContactImportantDate$Response(params: AddContactImportantDate$Params, context?: HttpContext): Observable<StrictHttpResponse<ImportantDateDto>> {
    const obs = addContactImportantDate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Add an important date to a contact.
   *
   * Guardar a data nao autoriza comunicacao: saber que hoje e o aniversario de alguem e uma
   * coisa, poder escrever para essa pessoa e outra, e quem responde a segunda sao as
   * preferencias de comunicacao.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `addContactImportantDate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  addContactImportantDate(params: AddContactImportantDate$Params, context?: HttpContext): Observable<ImportantDateDto> {
    const resp = this.addContactImportantDate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ImportantDateDto>): ImportantDateDto => r.body)
    );
  }

  /** Path part for operation `listCompanyImportantDates()` */
  static readonly ListCompanyImportantDatesPath = '/api/v1/companies/{companyId}/important-dates';

  /**
   * Important dates of a company.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `listCompanyImportantDates()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCompanyImportantDates$Response(params: ListCompanyImportantDates$Params, context?: HttpContext): Observable<StrictHttpResponse<Array<ImportantDateDto>>> {
    const obs = listCompanyImportantDates(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Important dates of a company.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `listCompanyImportantDates$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  listCompanyImportantDates(params: ListCompanyImportantDates$Params, context?: HttpContext): Observable<Array<ImportantDateDto>> {
    const resp = this.listCompanyImportantDates$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<Array<ImportantDateDto>>): Array<ImportantDateDto> => r.body)
    );
  }

  /** Path part for operation `addCompanyImportantDate()` */
  static readonly AddCompanyImportantDatePath = '/api/v1/companies/{companyId}/important-dates';

  /**
   * Add an important date to a company.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `addCompanyImportantDate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  addCompanyImportantDate$Response(params: AddCompanyImportantDate$Params, context?: HttpContext): Observable<StrictHttpResponse<ImportantDateDto>> {
    const obs = addCompanyImportantDate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Add an important date to a company.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `addCompanyImportantDate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  addCompanyImportantDate(params: AddCompanyImportantDate$Params, context?: HttpContext): Observable<ImportantDateDto> {
    const resp = this.addCompanyImportantDate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ImportantDateDto>): ImportantDateDto => r.body)
    );
  }

  /** Path part for operation `updateImportantDate()` */
  static readonly UpdateImportantDatePath = '/api/v1/important-dates/{id}';

  /**
   * Update an important date.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `updateImportantDate()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateImportantDate$Response(params: UpdateImportantDate$Params, context?: HttpContext): Observable<StrictHttpResponse<ImportantDateDto>> {
    const obs = updateImportantDate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Update an important date.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `updateImportantDate$Response()` instead.
   *
   * This method sends `application/json` and handles request body of type `application/json`.
   */
  updateImportantDate(params: UpdateImportantDate$Params, context?: HttpContext): Observable<ImportantDateDto> {
    const resp = this.updateImportantDate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<ImportantDateDto>): ImportantDateDto => r.body)
    );
  }

  /** Path part for operation `deactivateImportantDate()` */
  static readonly DeactivateImportantDatePath = '/api/v1/important-dates/{id}';

  /**
   * Deactivate an important date.
   *
   * Desativa, nao apaga. Apagar apagaria tambem o registro de que alguem um dia informou
   * aquilo, e a proxima pessoa perguntaria de novo. Para apagar de verdade existe a
   * anonimizacao LGPD, que e outro pedido, com outra trilha.
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `deactivateImportantDate()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateImportantDate$Response(params: DeactivateImportantDate$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = deactivateImportantDate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Deactivate an important date.
   *
   * Desativa, nao apaga. Apagar apagaria tambem o registro de que alguem um dia informou
   * aquilo, e a proxima pessoa perguntaria de novo. Para apagar de verdade existe a
   * anonimizacao LGPD, que e outro pedido, com outra trilha.
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `deactivateImportantDate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  deactivateImportantDate(params: DeactivateImportantDate$Params, context?: HttpContext): Observable<void> {
    const resp = this.deactivateImportantDate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

  /** Path part for operation `reactivateImportantDate()` */
  static readonly ReactivateImportantDatePath = '/api/v1/important-dates/{id}/reactivate';

  /**
   * Reactivate an important date.
   *
   *
   *
   * This method provides access to the full `HttpResponse`, allowing access to response headers.
   * To access only the response body, use `reactivateImportantDate()` instead.
   *
   * This method doesn't expect any request body.
   */
  reactivateImportantDate$Response(params: ReactivateImportantDate$Params, context?: HttpContext): Observable<StrictHttpResponse<void>> {
    const obs = reactivateImportantDate(this.http, this.rootUrl, params, context);
    return obs;
  }

  /**
   * Reactivate an important date.
   *
   *
   *
   * This method provides access only to the response body.
   * To access the full response (for headers, for example), `reactivateImportantDate$Response()` instead.
   *
   * This method doesn't expect any request body.
   */
  reactivateImportantDate(params: ReactivateImportantDate$Params, context?: HttpContext): Observable<void> {
    const resp = this.reactivateImportantDate$Response(params, context);
    return resp.pipe(
      map((r: StrictHttpResponse<void>): void => r.body)
    );
  }

}
