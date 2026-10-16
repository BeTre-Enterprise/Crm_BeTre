import { Component, EventEmitter, Input, Output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import { ActivityStatusBadge } from '../activity-status-badge/activity-status-badge';
import type { ActivityDto } from '../../models/activities.models';

@Component({
  selector: 'app-activity-card',
  imports: [ActivityStatusBadge, DateTimePipe, RouterLink],
  templateUrl: './activity-card.html',
  styleUrl: './activity-card.scss',
})
export class ActivityCard {
  @Input({ required: true }) activity!: ActivityDto;
  @Input() canWrite = false;
  @Input() canComplete = false;
  @Input() compact = false;

  @Output() readonly completeRequested = new EventEmitter<ActivityDto>();

  protected get relatedLabel(): string {
    return (
      this.activity.opportunityTitle ||
      this.activity.companyName ||
      this.activity.contactName ||
      this.activity.leadName ||
      'Sem vínculo comercial'
    );
  }

  protected get relatedRoute(): string[] | null {
    if (this.activity.opportunityId) return ['/app/opportunities', this.activity.opportunityId];
    if (this.activity.companyId) return ['/app/companies', this.activity.companyId];
    if (this.activity.contactId) return ['/app/contacts', this.activity.contactId];
    if (this.activity.leadId) return ['/app/leads', this.activity.leadId];
    return null;
  }

  protected complete(): void {
    if (this.canComplete && this.activity.status !== 'Done') {
      this.completeRequested.emit(this.activity);
    }
  }
}
