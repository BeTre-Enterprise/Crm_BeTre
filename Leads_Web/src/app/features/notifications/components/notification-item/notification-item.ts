import { Component, EventEmitter, Input, Output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';
import { DateTimeValue } from '@shared/ui/value/date-time-value';

import type {
  Notification,
  NotificationSeverity,
  NotificationTarget,
} from '../../models/notifications.models';
import {
  NOTIFICATION_SEVERITY_LABELS,
  notificationTarget,
  notificationTypeLabel,
} from '../../models/notifications.models';

@Component({
  selector: 'app-notification-item',
  imports: [DateTimeValue, RouterLink, StatusPill],
  templateUrl: './notification-item.html',
  styleUrl: './notification-item.scss',
})
export class NotificationItem {
  @Input({ required: true }) notification!: Notification;
  @Input() compact = false;
  @Input() markingRead = false;

  /**
   * Quantos avisos o item representa, quando ele fala por um grupo.
   *
   * Um por causa: três avisos da mesma proposta ocupariam três linhas dizendo a mesma coisa.
   */
  @Input() groupCount = 1;

  @Output() readonly markRead = new EventEmitter<Notification>();

  protected target(): NotificationTarget | null {
    return notificationTarget(this.notification);
  }

  protected typeLabel(): string {
    return notificationTypeLabel(this.notification.type);
  }

  protected severityLabel(): string {
    return NOTIFICATION_SEVERITY_LABELS[this.severity()];
  }

  protected severityTone(): StatusPillTone {
    switch (this.severity()) {
      case 'Critical':
        return 'danger';
      case 'Warning':
        return 'warning';
      default:
        return 'neutral';
    }
  }

  /** Verdadeiro quando o item fala por mais de um aviso da mesma causa. */
  protected isGrouped(): boolean {
    return this.groupCount > 1;
  }

  private severity(): NotificationSeverity {
    return this.notification.severity ?? 'Info';
  }

  protected requestMarkRead(event: Event): void {
    event.preventDefault();
    event.stopPropagation();

    if (!this.notification.isRead && !this.markingRead) {
      this.markRead.emit(this.notification);
    }
  }
}
