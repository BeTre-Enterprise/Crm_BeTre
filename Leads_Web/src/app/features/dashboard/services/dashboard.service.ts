import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import type {
  CrmMyWorkDto,
  GetCrmMyWork$Params,
  GetCrmWorkQueue$Params,
  WorkQueueResponse,
} from '@core/api/generated';
import { ApiApiService } from '@core/api/generated';

import type { DashboardFilters, WorkQueueFilters } from '../models/dashboard.models';

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly api = inject(ApiApiService);

  getMyWork(filters: DashboardFilters): Observable<CrmMyWorkDto> {
    return this.api.getCrmMyWork(this.toMyWorkParams(filters));
  }

  /**
   * A fila priorizada.
   *
   * O ranking vem pronto do servidor e não é reordenado aqui: reordenar no cliente faria a
   * primeira página deixar de ser "o mais urgente" e passar a ser "o mais urgente entre os
   * vinte que couberam".
   */
  getWorkQueue(filters: WorkQueueFilters): Observable<WorkQueueResponse> {
    const params: GetCrmWorkQueue$Params = {
      page: filters.page ?? 1,
      pageSize: filters.pageSize ?? 20,
      type: filters.type ?? undefined,
      minSeverity: filters.minSeverity ?? undefined,
      ownerId: filters.ownerId ?? undefined,
      timeZone: filters.timeZone ?? undefined,
    };

    return this.api.getCrmWorkQueue(params);
  }

  private toMyWorkParams(filters: DashboardFilters): GetCrmMyWork$Params {
    return this.cleanParams(filters);
  }

  private cleanParams(filters: DashboardFilters): DashboardFilters {
    return {
      from: filters.from || null,
      to: filters.to || null,
      ownerId: filters.ownerId || null,
    };
  }
}
