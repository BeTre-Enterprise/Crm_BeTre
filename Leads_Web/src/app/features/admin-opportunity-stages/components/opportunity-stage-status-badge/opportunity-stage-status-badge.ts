import { Component, Input } from '@angular/core';
import { StatusPill } from '@shared/ui/status-pill/status-pill';

@Component({
  selector: 'app-opportunity-stage-status-badge',
  imports: [StatusPill],
  template: `<app-status-pill [label]="active ? 'Ativo' : 'Inativo'" [tone]="active ? 'success' : 'muted'" />`,
})
export class OpportunityStageStatusBadge {
  @Input() active = true;
}
