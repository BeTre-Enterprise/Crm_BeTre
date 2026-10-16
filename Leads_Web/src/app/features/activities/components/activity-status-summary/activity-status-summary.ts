import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-activity-status-summary',
  templateUrl: './activity-status-summary.html',
  styleUrl: './activity-status-summary.scss',
})
export class ActivityStatusSummary {
  @Input() visibleCount = 0;
  @Input() openCount = 0;
  @Input() highPriorityCount = 0;
  @Input() ownerCount = 0;
}
