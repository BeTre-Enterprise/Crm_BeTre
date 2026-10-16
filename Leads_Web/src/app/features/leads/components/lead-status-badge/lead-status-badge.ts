import { Component, Input } from '@angular/core';

import type { LeadStatus } from '@core/api/generated';
import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';

@Component({
  selector: 'app-lead-status-badge',
  imports: [StatusPill],
  template: `<app-status-pill [label]="label" [tone]="tone" />`,
})
export class LeadStatusBadge {
  @Input() status: LeadStatus | string | null | undefined = null;

  protected get label(): string {
    switch (this.status) {
      case 'Created':
        return 'Novo';
      case 'Emailed':
        return 'Em contato';
      case 'Processed':
        return 'Qualificado';
      case 'Discarded':
        return 'Desqualificado';
      default:
        return this.status || '-';
    }
  }

  protected get tone(): StatusPillTone {
    if (this.status === 'Processed') return 'success';
    if (this.status === 'Created') return 'info';
    if (this.status === 'Emailed') return 'warning';
    return 'muted';
  }
}
