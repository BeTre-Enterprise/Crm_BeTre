import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, tap } from 'rxjs';

import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  ActivityDto,
  ActivityFilters,
  ActivityOutcome,
  ActivityPage,
  ActivityUpsertRequest,
  MyAgendaFilter,
  MyAgendaResponse,
} from '../models/activities.models';
import { ActivityRefreshService } from './activity-refresh.service';

@Injectable({ providedIn: 'root' })
export class ActivitiesService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);
  private readonly refresh = inject(ActivityRefreshService);

  search(filters: ActivityFilters): Observable<ActivityPage> {
    return this.http.get<ActivityPage>(this.url('/api/v1/activities'), {
      params: toHttpParams(filters),
    });
  }

  agenda(params: {
    filter?: MyAgendaFilter;
    page?: number;
    pageSize?: number;
    from?: string | null;
    to?: string | null;
    ownerId?: string | null;
    timeZone?: string | null;
  }): Observable<MyAgendaResponse> {
    return this.http.get<MyAgendaResponse>(this.url('/api/v1/activities/my-agenda'), {
      params: toHttpParams(params),
    });
  }

  getById(id: string): Observable<ActivityDto> {
    return this.http.get<ActivityDto>(this.url(`/api/v1/activities/${id}`));
  }

  create(body: ActivityUpsertRequest): Observable<ActivityDto> {
    return this.http
      .post<ActivityDto>(this.url('/api/v1/activities'), body)
      .pipe(tap(() => this.refresh.notify('created')));
  }

  update(id: string, body: ActivityUpsertRequest): Observable<ActivityDto> {
    return this.http
      .put<ActivityDto>(this.url(`/api/v1/activities/${id}`), body)
      .pipe(tap(() => this.refresh.notify('updated')));
  }

  /**
   * Conclui registrando o desfecho.
   *
   * O corpo é opcional na API por compatibilidade, mas aqui ele é sempre enviado: uma
   * conclusão sem resultado grava a mesma linha para "o cliente topou" e "ninguém atendeu",
   * e a distinção é irrecuperável depois.
   */
  complete(
    id: string,
    outcome: ActivityOutcome,
    outcomeNotes?: string | null,
  ): Observable<ActivityDto> {
    return this.http
      .post<ActivityDto>(this.url(`/api/v1/activities/${id}/complete`), {
        outcome,
        outcomeNotes: outcomeNotes || null,
      })
      .pipe(tap(() => this.refresh.notify('completed')));
  }

  start(id: string): Observable<ActivityDto> {
    return this.http
      .post<ActivityDto>(this.url(`/api/v1/activities/${id}/start`), {})
      .pipe(tap(() => this.refresh.notify('updated')));
  }

  /** Cancelar não é apagar: a atividade continua no histórico, com o motivo. */
  cancel(id: string, reason?: string | null): Observable<ActivityDto> {
    return this.http
      .post<ActivityDto>(this.url(`/api/v1/activities/${id}/cancel`), { reason: reason || null })
      .pipe(tap(() => this.refresh.notify('updated')));
  }

  delete(id: string): Observable<void> {
    return this.http
      .delete<void>(this.url(`/api/v1/activities/${id}`))
      .pipe(tap(() => this.refresh.notify('deleted')));
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
