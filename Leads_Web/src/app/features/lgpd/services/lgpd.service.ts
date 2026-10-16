import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiApiService } from '@core/api/generated/services/api-api.service';

import type {
  LgpdAnonymizePayload,
  LgpdExportResponse,
  LgpdRetentionPolicy,
} from '../models/lgpd.models';

@Injectable({ providedIn: 'root' })
export class LgpdService {
  private readonly api = inject(ApiApiService);

  exportByEmail(email: string): Observable<LgpdExportResponse> {
    return this.api.exportLgpdDataSubject({ email });
  }

  anonymize(payload: LgpdAnonymizePayload) {
    return this.api.anonymizeLgpdDataSubject({ body: payload });
  }

  listRetentionPolicies(): Observable<readonly LgpdRetentionPolicy[]> {
    return this.api.listLgpdRetentionPolicies();
  }
}
