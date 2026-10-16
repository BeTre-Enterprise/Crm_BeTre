import { Component, Input } from '@angular/core';

import { StatusPill } from '@shared/ui/status-pill/status-pill';

import { proposalStatusLabel, proposalStatusTone } from '../../models/proposal-status';
import type { ProposalStatus } from '../../models/proposals.models';

@Component({
  selector: 'app-proposal-status-badge',
  imports: [StatusPill],
  template: `<app-status-pill [label]="label" [tone]="tone" />`,
})
export class ProposalStatusBadge {
  @Input() status: ProposalStatus | string | null | undefined = null;

  protected get label(): string {
    return proposalStatusLabel(this.status);
  }

  protected get tone() {
    return proposalStatusTone(this.status);
  }
}
