import { Component, Input } from '@angular/core';

import { EmptyState } from '@shared/ui/states/empty-state';

import { DataSubjectEntityCard } from '../data-subject-entity-card/data-subject-entity-card';
import {
  countTotalEntities,
  groupEntitiesByType,
  type LgpdExportResponse,
} from '../../models/lgpd.models';

@Component({
  selector: 'app-lgpd-export-result',
  imports: [DataSubjectEntityCard, EmptyState],
  templateUrl: './lgpd-export-result.html',
  styleUrl: './lgpd-export-result.scss',
})
export class LgpdExportResult {
  @Input() result: LgpdExportResponse | null = null;

  protected get groups() {
    return groupEntitiesByType(this.result?.entities);
  }

  protected get total(): number {
    return countTotalEntities(this.result);
  }
}
