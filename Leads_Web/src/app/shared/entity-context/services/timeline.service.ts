import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { ApiApiService } from '@core/api/generated';
import { ApiConfiguration } from '@core/api/generated/api-configuration';

import type {
  EntityContext,
  EntityTimelinePage,
  OpportunityTimelineEventCreateRequest,
} from '../models/entity-context.model';

@Injectable({ providedIn: 'root' })
export class EntityTimelineService {
  private readonly api = inject(ApiApiService);
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  /**
   * A timeline de um registro.
   *
   * `includeRelated` e a diferenca entre "o que aconteceu nesta conta" — incluindo os
   * contatos e negocios dela — e "o que mudou nesta ficha". As duas perguntas existem, e
   * escolher uma delas em silencio responderia a errada para metade dos casos.
   */
  list(
    context: EntityContext,
    options: {
      page?: number;
      pageSize?: number;
      eventType?: string | null;
      channel?: string | null;
      from?: string | null;
      to?: string | null;
      includeRelated?: boolean;
    } = {},
  ): Observable<EntityTimelinePage> {
    return this.api.searchTimeline({
      entityType: context.entityType,
      entityId: context.entityId,
      eventType: options.eventType || undefined,
      channel: options.channel || undefined,
      from: options.from || undefined,
      to: options.to || undefined,
      includeRelated: options.includeRelated ?? true,
      page: options.page ?? 1,
      pageSize: options.pageSize ?? 20,
    });
  }

  createOpportunityEvent(
    opportunityId: string,
    body: OpportunityTimelineEventCreateRequest,
  ): Observable<unknown> {
    return this.http.post(
      `${this.config.rootUrl}/api/v1/opportunities/${opportunityId}/timeline-events`,
      body,
    );
  }
}
