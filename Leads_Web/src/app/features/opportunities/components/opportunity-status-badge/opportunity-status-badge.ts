import { Component, Input } from '@angular/core';

import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';

import type { OpportunityStatus } from '../../models/opportunities.models';

@Component({
  selector: 'app-opportunity-status-badge',
  imports: [StatusPill],
  template: '<app-status-pill [label]="label" [tone]="tone" />',
})
export class OpportunityStatusBadge {
  @Input() status: OpportunityStatus | string | null | undefined = 'Open';

  protected get label(): string {
    switch (this.status) {
      case 'Won':
        return 'Ganha';
      case 'Lost':
        return 'Perdida';
      default:
        return 'Aberta';
    }
  }

  protected get tone(): StatusPillTone {
    if (this.status === 'Won') return 'success';
    if (this.status === 'Lost') return 'danger';
    return 'brand';
  }
}
