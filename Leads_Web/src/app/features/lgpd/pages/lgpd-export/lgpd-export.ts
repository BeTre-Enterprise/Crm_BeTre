import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { LgpdExportForm } from '../../components/lgpd-export-form/lgpd-export-form';
import { LgpdExportResult } from '../../components/lgpd-export-result/lgpd-export-result';
import type { LgpdExportResponse } from '../../models/lgpd.models';
import { LgpdService } from '../../services/lgpd.service';

@Component({
  selector: 'app-lgpd-export-page',
  imports: [
    ErrorState,
    LgpdExportForm,
    LgpdExportResult,
    LoadingState,
    PageHeader,
    RouterLink,
    RouterLinkActive,
  ],
  templateUrl: './lgpd-export.html',
  styleUrl: './lgpd-page.scss',
})
export class LgpdExportPage {
  private readonly lgpdService = inject(LgpdService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly result = signal<LgpdExportResponse | null>(null);

  protected export(email: string): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.lgpdService
      .exportByEmail(email)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível exportar os dados do titular.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.result.set(result));
  }
}
