import { Component, EventEmitter, Input, Output } from '@angular/core';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DateTimeValue } from '@shared/ui/value/date-time-value';

import {
  auditActionTone,
  auditEntityLink,
  type AuditEntityLink,
  type AuditLogDto,
} from '../../models/audit-logs.models';

@Component({
  selector: 'app-audit-log-row',
  imports: [ActionButton, DateTimeValue],
  templateUrl: './audit-log-row.html',
  styleUrl: './audit-log-row.scss',
  host: { class: 'audit-log-row-host' },
})
export class AuditLogRow {
  @Input({ required: true }) log!: AuditLogDto;

  @Output() readonly detailRequested = new EventEmitter<AuditLogDto>();

  protected get tone(): string {
    return auditActionTone(this.log.action);
  }

  protected get entityLink(): AuditEntityLink | null {
    return auditEntityLink(this.log);
  }

  protected openDetail(): void {
    this.detailRequested.emit(this.log);
  }
}
