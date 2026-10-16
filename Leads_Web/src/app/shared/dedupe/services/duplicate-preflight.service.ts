import { inject, Injectable } from '@angular/core';
import { of, type Observable } from 'rxjs';
import { catchError } from 'rxjs/operators';

import type {
  CompanyPreflightRequest,
  ContactPreflightRequest,
  DuplicateCandidatesResponse,
  LeadPreflightRequest,
} from '@core/api/generated';
import { CompaniesApiService } from '@core/api/generated/services/companies-api.service';
import { ContactsApiService } from '@core/api/generated/services/contacts-api.service';
import { LeadsApiService } from '@core/api/generated/services/leads-api.service';

/** Quanto o usuário precisa parar de digitar antes de a checagem valer a pena. */
export const DUPLICATE_PREFLIGHT_DEBOUNCE_MS = 600;

/**
 * Consulta duplicatas antes de o registro existir.
 *
 * Uma falha aqui devolve "nenhum candidato" em vez de propagar o erro: o preflight é um
 * auxílio, não um pré-requisito. Bloquear o cadastro porque a checagem de duplicidade caiu
 * seria trocar um problema de qualidade de dado por um de indisponibilidade — e o `INSERT`
 * continua protegido pelas constraints de identidade.
 */
@Injectable({ providedIn: 'root' })
export class DuplicatePreflightService {
  private readonly leads = inject(LeadsApiService);
  private readonly companies = inject(CompaniesApiService);
  private readonly contacts = inject(ContactsApiService);

  /**
   * Há sinal suficiente para valer uma consulta?
   *
   * Sem um mínimo, cada tecla dispararia uma busca que não pode encontrar nada — e um nome
   * com duas letras casaria com meia base.
   */
  static hasEnoughSignal(values: readonly (string | null | undefined)[]): boolean {
    return values.some((value) => (value ?? '').trim().length >= 3);
  }

  lead(request: LeadPreflightRequest): Observable<DuplicateCandidatesResponse | null> {
    return this.leads.preflightLeadDuplicates({ body: request }).pipe(catchError(() => of(null)));
  }

  company(request: CompanyPreflightRequest): Observable<DuplicateCandidatesResponse | null> {
    return this.companies
      .preflightCompanyDuplicates({ body: request })
      .pipe(catchError(() => of(null)));
  }

  contact(request: ContactPreflightRequest): Observable<DuplicateCandidatesResponse | null> {
    return this.contacts
      .preflightContactDuplicates({ body: request })
      .pipe(catchError(() => of(null)));
  }
}
