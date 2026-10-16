import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiConfiguration } from '@core/api/generated/api-configuration';
import { toHttpParams } from '@core/http/to-http-params';

import type {
  PagedResult,
  PricingTemplateDto,
  PricingTemplateFilters,
  PricingTemplateUpsertRequest,
} from '../models/pricing-templates.models';

@Injectable({ providedIn: 'root' })
export class PricingTemplatesService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  search(filters: PricingTemplateFilters): Observable<PagedResult<PricingTemplateDto>> {
    return this.http.get<PagedResult<PricingTemplateDto>>(this.url('/api/v1/pricing-templates'), {
      params: toHttpParams({ ...filters }),
    });
  }

  getById(id: string): Observable<PricingTemplateDto> {
    return this.http.get<PricingTemplateDto>(this.url(`/api/v1/pricing-templates/${id}`));
  }

  create(body: PricingTemplateUpsertRequest): Observable<PricingTemplateDto> {
    return this.http.post<PricingTemplateDto>(this.url('/api/v1/pricing-templates'), body);
  }

  update(id: string, body: PricingTemplateUpsertRequest): Observable<PricingTemplateDto> {
    return this.http.put<PricingTemplateDto>(this.url(`/api/v1/pricing-templates/${id}`), body);
  }

  deactivate(id: string): Observable<PricingTemplateDto> {
    return this.http.post<PricingTemplateDto>(
      this.url(`/api/v1/pricing-templates/${id}/deactivate`),
      {},
    );
  }

  private url(path: string): string {
    return `${this.config.rootUrl}${path}`;
  }
}
