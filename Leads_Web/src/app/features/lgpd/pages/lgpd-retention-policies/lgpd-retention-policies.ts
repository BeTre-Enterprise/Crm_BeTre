import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { LgpdRetentionList } from '../../components/lgpd-retention-list/lgpd-retention-list';
import type { LgpdRetentionPolicy } from '../../models/lgpd.models';
import { LgpdService } from '../../services/lgpd.service';

@Component({
  selector: 'app-lgpd-retention-policies-page',
  imports: [ErrorState, LgpdRetentionList, LoadingState, PageHeader, RouterLink, RouterLinkActive],
  templateUrl: './lgpd-retention-policies.html',
  styleUrl: '../lgpd-export/lgpd-page.scss',
})
export class LgpdRetentionPoliciesPage {
  private readonly lgpdService = inject(LgpdService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly policies = signal<readonly LgpdRetentionPolicy[]>([]);

  constructor() {
    this.lgpdService
      .listRetentionPolicies()
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar as políticas de retenção.');
          return of([]);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((policies) => this.policies.set(policies));
  }
}
