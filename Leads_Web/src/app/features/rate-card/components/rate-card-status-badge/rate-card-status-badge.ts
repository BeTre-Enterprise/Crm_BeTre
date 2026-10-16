import { Component, Input } from '@angular/core';
import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';

import type { RateCardStatus } from '../../models/rate-card.models';

@Component({
  selector: 'app-rate-card-status-badge',
  imports: [StatusPill],
  template: `<app-status-pill [label]="label()" [tone]="tone()" />`,
})
export class RateCardStatusBadge {
  @Input({ required: true }) status!: RateCardStatus;

  protected label(): string {
    const labels: Record<RateCardStatus, string> = {
      current: 'Vigente',
      future: 'Futuro',
      expired: 'Expirado',
    };
    return labels[this.status] ?? this.status;
  }

  protected tone(): StatusPillTone {
    if (this.status === 'current') return 'success';
    if (this.status === 'future') return 'warning';
    return 'danger';
  }
}
