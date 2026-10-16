import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type { AuditLogDto, AuditLogFilters, AuditLogsPage } from '../models/audit-logs.models';

@Injectable({ providedIn: 'root' })
export class AuditLogsService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  search(filters: AuditLogFilters): Observable<AuditLogsPage> {
    return this.http.get<AuditLogsPage>(this.url('/api/v1/audit-logs'), {
      params: toHttpParams({ ...filters }),
    });
  }

  getById(id: string): Observable<AuditLogDto> {
    return this.http.get<AuditLogDto>(this.url(`/api/v1/audit-logs/${id}`));
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
