import { Component, Input } from '@angular/core';

import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';

import type { EstimateStatus } from '../../models/estimates.models';

@Component({
  selector: 'app-estimate-status-badge',
  imports: [StatusPill],
  template: `
    <app-status-pill [tone]="tone" [label]="label" />
  `,
})
export class EstimateStatusBadge {
  @Input() status: EstimateStatus | undefined | null = 'Draft';

  protected get label(): string {
    return this.status === 'Approved' ? 'Aprovado' : 'Rascunho';
  }

  protected get tone(): StatusPillTone {
    return this.status === 'Approved' ? 'success' : 'muted';
  }
}