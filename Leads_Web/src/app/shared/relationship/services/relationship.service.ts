import { inject, Injectable } from '@angular/core';
import type { Observable } from 'rxjs';

import {
  CommunicationApiService,
  ImportantDatesApiService,
  type CommunicationChannel,
  type CommunicationDecisionDto,
  type CommunicationPreferenceChangeDto,
  type CommunicationPreferenceDto,
  type CommunicationPurpose,
  type ImportantDateDto,
  type ImportantDateUpsertRequest,
  type RecordPreferenceRequest,
} from '@core/api/generated';

/**
 * Datas importantes e preferências de comunicação, do lado do CRM.
 *
 * As duas coisas moram no mesmo serviço porque respondem à mesma pergunta prática — o que
 * eu posso mandar para esta pessoa, e quando faz sentido mandar — e porque aparecem juntas
 * na mesma seção da tela. Separá-las em dois serviços obrigaria toda tela a injetar os dois.
 */
@Injectable({ providedIn: 'root' })
export class RelationshipService {
  // Dois serviços gerados, e não o `ApiApiService` genérico: operação sem etiqueta no
  // O serviço catch-all, que o `AuthService` injeta, vive no bundle
  // inicial — todo mundo que abre o CRM baixaria estas onze operações.
  private readonly dates = inject(ImportantDatesApiService);
  private readonly communication = inject(CommunicationApiService);

  contactDates(contactId: string): Observable<ImportantDateDto[]> {
    return this.dates.listContactImportantDates({ contactId });
  }

  companyDates(companyId: string): Observable<ImportantDateDto[]> {
    return this.dates.listCompanyImportantDates({ companyId });
  }

  addContactDate(
    contactId: string,
    body: ImportantDateUpsertRequest,
  ): Observable<ImportantDateDto> {
    return this.dates.addContactImportantDate({ contactId, body });
  }

  addCompanyDate(
    companyId: string,
    body: ImportantDateUpsertRequest,
  ): Observable<ImportantDateDto> {
    return this.dates.addCompanyImportantDate({ companyId, body });
  }

  updateDate(id: string, body: ImportantDateUpsertRequest): Observable<ImportantDateDto> {
    return this.dates.updateImportantDate({ id, body });
  }

  /** Desativa: a data sai das telas e continua na lista. Não existe apagar por aqui. */
  deactivateDate(id: string): Observable<void> {
    return this.dates.deactivateImportantDate({ id });
  }

  reactivateDate(id: string): Observable<void> {
    return this.dates.reactivateImportantDate({ id });
  }

  preferences(contactId: string): Observable<CommunicationPreferenceDto[]> {
    return this.communication.listCommunicationPreferences({ contactId });
  }

  preferenceHistory(contactId: string): Observable<CommunicationPreferenceChangeDto[]> {
    return this.communication.communicationPreferenceHistory({ contactId });
  }

  recordPreference(
    contactId: string,
    body: RecordPreferenceRequest,
  ): Observable<CommunicationPreferenceDto> {
    return this.communication.recordCommunicationPreference({ contactId, body });
  }

  canSend(
    contactId: string,
    channel: CommunicationChannel,
    purpose: CommunicationPurpose,
  ): Observable<CommunicationDecisionDto> {
    return this.communication.canSendCommunication({ contactId, channel, purpose });
  }
}
