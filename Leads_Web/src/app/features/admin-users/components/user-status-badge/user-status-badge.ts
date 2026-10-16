import { Component, Input } from '@angular/core';
import { StatusPill } from '@shared/ui/status-pill/status-pill';

@Component({
  selector: 'app-user-status-badge',
  imports: [StatusPill],
  template: `<app-status-pill [label]="active ? 'Ativo' : 'Inativo'" [tone]="active ? 'success' : 'danger'" />`,
})
export class UserStatusBadge {
  @Input() active = true;
}
