import { Component, Input } from '@angular/core';

import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';

import type { ActivityDto, ActivityStatus, MyAgendaItemDto } from '../../models/activities.models';

@Component({
  selector: 'app-activity-status-badge',
  imports: [StatusPill],
  templateUrl: './activity-status-badge.html',
})
export class ActivityStatusBadge {
  @Input() activity: (ActivityDto & Partial<MyAgendaItemDto>) | null = null;
  @Input() status: ActivityStatus | null | undefined = null;

  protected get label(): string {
    if (this.activity?.status === 'Done' || this.status === 'Done') return 'Concluída';
    if (this.activity?.isOverdue) return 'Atrasada';
    if (this.activity?.isDueToday) return 'Hoje';
    return 'Aberta';
  }

  protected get tone(): StatusPillTone {
    if (this.activity?.status === 'Done' || this.status === 'Done') return 'success';
    if (this.activity?.isOverdue) return 'danger';
    if (this.activity?.isDueToday) return 'warning';
    return 'brand';
  }
}
