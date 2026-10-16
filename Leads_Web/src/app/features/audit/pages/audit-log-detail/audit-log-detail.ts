import { Location } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { DateTimeValue } from '@shared/ui/value/date-time-value';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { PageHeader } from '@shared/ui/page-header/page-header';

import { JsonViewer } from '../../components/json-viewer/json-viewer';
import { auditActionTone, auditEntityLink, type AuditLogDto } from '../../models/audit-logs.models';
import { AuditLogsService } from '../../services/audit-logs.service';

@Component({
  selector: 'app-audit-log-detail-page',
  imports: [ActionButton, DateTimeValue, ErrorState, JsonViewer, LoadingState, PageHeader],
  templateUrl: './audit-log-detail.html',
  styleUrl: './audit-log-detail.scss',
})
export class AuditLogDetailPage {
  private readonly route = inject(ActivatedRoute);
  private readonly location = inject(Location);
  private readonly auditLogsService = inject(AuditLogsService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly auditLog = signal<AuditLogDto | null>(null);

  constructor() {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    const stateLog = this.location.getState() as { auditLog?: AuditLogDto };

    if (stateLog.auditLog?.id === id) {
      this.auditLog.set(stateLog.auditLog);
      this.loading.set(false);
      return;
    }

    this.auditLogsService
      .getById(id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o evento de auditoria.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((log) => {
        this.auditLog.set(log);
      });
  }

  protected get tone(): string {
    const log = this.auditLog();
    return log ? auditActionTone(log.action) : 'info';
  }

  protected get entityLink() {
    const log = this.auditLog();
    return log ? auditEntityLink(log) : null;
  }
}
