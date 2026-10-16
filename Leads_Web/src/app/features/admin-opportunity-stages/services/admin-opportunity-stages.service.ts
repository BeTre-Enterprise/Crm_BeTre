import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';

import { ApiConfiguration } from '@core/api/generated/api-configuration';

import {
  orderStages,
  type OpportunityStageDto,
  type OpportunityStageUpsertRequest,
  type ReorderOpportunityStagesRequest,
} from '../models/opportunity-stages.models';

@Injectable({ providedIn: 'root' })
export class AdminOpportunityStagesService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  list(): Observable<readonly OpportunityStageDto[]> {
    return this.http
      .get<readonly OpportunityStageDto[]>(this.url('/api/v1/opportunity-stages'))
      .pipe(map((stages) => orderStages(stages ?? [])));
  }

  getById(id: string): Observable<OpportunityStageDto> {
    return this.http.get<OpportunityStageDto>(this.url(`/api/v1/opportunity-stages/${id}`));
  }

  create(body: OpportunityStageUpsertRequest): Observable<OpportunityStageDto> {
    return this.http.post<OpportunityStageDto>(this.url('/api/v1/opportunity-stages'), body);
  }

  update(id: string, body: OpportunityStageUpsertRequest): Observable<OpportunityStageDto> {
    return this.http.put<OpportunityStageDto>(this.url(`/api/v1/opportunity-stages/${id}`), body);
  }

  deactivate(id: string): Observable<OpportunityStageDto> {
    return this.http.post<OpportunityStageDto>(
      this.url(`/api/v1/opportunity-stages/${id}/deactivate`),
      {},
    );
  }

  reorder(body: ReorderOpportunityStagesRequest): Observable<readonly OpportunityStageDto[]> {
    return this.http
      .post<readonly OpportunityStageDto[]>(
        this.url('/api/v1/opportunity-stages/reorder'),
        body,
      )
      .pipe(map((stages) => orderStages(stages ?? [])));
  }

  activate(id: string): Observable<OpportunityStageDto> {
    return this.http.post<OpportunityStageDto>(
      this.url(`/api/v1/opportunity-stages/${id}/activate`),
      {},
    );
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
