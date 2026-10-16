import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import type { LeadCreateRequest, LeadCreateResponse } from '@core/api/generated';
import { ApiApiService } from '@core/api/generated';

@Injectable({ providedIn: 'root' })
export class PublicLeadService {
  private readonly api = inject(ApiApiService);

  createLead(payload: LeadCreateRequest): Observable<LeadCreateResponse> {
    return this.api.createLead({ body: payload });
  }
}
