import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type { LgpdAnonymizeResponse } from '@core/api/generated';
import { ToastService } from '@core/services/toast.service';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { LgpdAnonymizeForm } from '../../components/lgpd-anonymize-form/lgpd-anonymize-form';
import { totalAnonymized, type LgpdAnonymizePayload } from '../../models/lgpd.models';
import { LgpdService } from '../../services/lgpd.service';

@Component({
  selector: 'app-lgpd-anonymize-page',
  imports: [
    ConfirmDialog,
    ErrorState,
    LgpdAnonymizeForm,
    LoadingState,
    PageHeader,
    RouterLink,
    RouterLinkActive,
  ],
  templateUrl: './lgpd-anonymize.html',
  styleUrl: '../lgpd-export/lgpd-page.scss',
})
export class LgpdAnonymizePage {
  private readonly lgpdService = inject(LgpdService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);

  protected readonly loading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly pendingPayload = signal<LgpdAnonymizePayload | null>(null);
  protected readonly result = signal<LgpdAnonymizeResponse | null>(null);

  protected prepare(payload: LgpdAnonymizePayload): void {
    this.errorMessage.set('');
    this.pendingPayload.set(payload);
  }

  protected anonymize(): void {
    const payload = this.pendingPayload();
    if (!payload) return;

    this.loading.set(true);
    this.errorMessage.set('');

    this.lgpdService
      .anonymize(payload)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível executar a anonimização.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => {
        this.pendingPayload.set(null);
        this.result.set(response);

        if (response?.anonymized) {
          this.toasts.success(
            'Anonimização concluída',
            'Dados pessoais estruturados foram tratados.',
          );
        }
      });
  }

  protected total(response: LgpdAnonymizeResponse): number {
    return totalAnonymized(response.counts);
  }
}
