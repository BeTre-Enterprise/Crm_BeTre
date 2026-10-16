import { Component, Input } from '@angular/core';
import { StatusPill } from '@shared/ui/status-pill/status-pill';

@Component({
  selector: 'app-service-catalog-status-badge',
  imports: [StatusPill],
  template: `<app-status-pill [label]="active ? 'Ativo' : 'Inativo'" [tone]="active ? 'success' : 'muted'" />`,
})
export class ServiceCatalogStatusBadge {
  @Input() active: boolean | null | undefined = true;
}
