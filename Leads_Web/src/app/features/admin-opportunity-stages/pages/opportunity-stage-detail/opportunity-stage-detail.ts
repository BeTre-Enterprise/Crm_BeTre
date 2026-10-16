import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { ToastService } from '@core/services/toast.service';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { OpportunityStageStatusBadge } from '../../components/opportunity-stage-status-badge/opportunity-stage-status-badge';
import type { OpportunityStageDto } from '../../models/opportunity-stages.models';
import { AdminOpportunityStagesService } from '../../services/admin-opportunity-stages.service';

@Component({
  selector: 'app-opportunity-stage-detail-page',
  imports: [
    ActionButton,
    ConfirmDialog,
    DateTimePipe,
    ErrorState,
    LoadingState,
    OpportunityStageStatusBadge,
    PageHeader,
    RouterLink,
  ],
  templateUrl: './opportunity-stage-detail.html',
  styleUrl: './opportunity-stage-detail.scss',
})
export class OpportunityStageDetailPage {
  private readonly stagesService = inject(AdminOpportunityStagesService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly loading = signal(true);
  protected readonly actionLoading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly stage = signal<OpportunityStageDto | null>(null);
  protected readonly deactivateOpen = signal(false);
  protected readonly activateOpen = signal(false);

  constructor() {
    this.load();
  }

  protected deactivate(): void {
    this.actionLoading.set(true);
    this.stagesService
      .deactivate(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível desativar', 'Revise a etapa e tente novamente.');
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.deactivateOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((stage) => {
        if (!stage) return;
        this.stage.set(stage);
        this.toasts.success('Etapa desativada', 'A etapa saiu dos fluxos ativos do pipeline.');
      });
  }

  protected activate(): void {
    this.actionLoading.set(true);
    this.stagesService
      .activate(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível ativar', 'Revise a etapa e tente novamente.');
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.activateOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((stage) => {
        if (!stage) return;
        this.stage.set(stage);
        this.toasts.success('Etapa ativada', 'A etapa voltou aos fluxos ativos do pipeline.');
      });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.stagesService
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a etapa do funil.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((stage) => this.stage.set(stage));
  }
}
