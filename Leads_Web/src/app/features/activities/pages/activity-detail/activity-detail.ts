import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, map, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { ConfirmDialog, type ConfirmDecision } from '@shared/ui/dialogs/confirm-dialog';

import { ActivityStatusBadge } from '../../components/activity-status-badge/activity-status-badge';
import type { ActivityDto, ActivityOutcome, ActivityType } from '../../models/activities.models';
import {
  ACTIVITY_OUTCOME_OPTIONS,
  ACTIVITY_PRIORITY_OPTIONS,
  ACTIVITY_RECURRENCE_OPTIONS,
  ACTIVITY_TYPE_OPTIONS,
} from '../../models/activities.models';
import { ActivitiesService } from '../../services/activities.service';

@Component({
  selector: 'app-activity-detail-page',
  imports: [
    ActionButton,
    ActivityStatusBadge,
    DateTimePipe,
    ErrorState,
    LoadingState,
    OwnerAvatar,
    PageHeader,
    ConfirmDialog,
    RouterLink,
  ],
  templateUrl: './activity-detail.html',
  styleUrl: './activity-detail.scss',
})
export class ActivityDetailPage {
  private readonly activities = inject(ActivitiesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly loading = signal(true);
  protected readonly actionLoading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly activity = signal<ActivityDto | null>(null);
  protected readonly deleteOpen = signal(false);
  protected readonly completeOpen = signal(false);
  protected readonly cancelOpen = signal(false);

  protected readonly outcomeOptions = ACTIVITY_OUTCOME_OPTIONS.map((option) => ({
    id: option.value,
    label: option.label,
  }));

  constructor() {
    this.load();
  }

  /**
   * O rótulo do tipo, vindo do catálogo compartilhado.
   *
   * Era um mapa local com seis entradas. Quando a API ganhou WhatsApp, follow-up, lembrete e
   * compromisso, um mapa local diria "Atividade" para os quatro — e ninguém notaria até
   * alguém perguntar por que a ligação de WhatsApp aparece sem nome.
   */
  protected typeLabel(type: ActivityType | null | undefined): string {
    return ACTIVITY_TYPE_OPTIONS.find((option) => option.value === type)?.label ?? 'Atividade';
  }

  protected priorityLabel(activity: ActivityDto): string {
    return (
      ACTIVITY_PRIORITY_OPTIONS.find((option) => option.value === activity.priority)?.label ??
      'Normal'
    );
  }

  protected outcomeLabel(activity: ActivityDto): string {
    return (
      ACTIVITY_OUTCOME_OPTIONS.find((option) => option.value === activity.outcome)?.label ?? ''
    );
  }

  protected recurrenceLabel(activity: ActivityDto): string {
    if (!activity.recurrence || activity.recurrence === 'None') return '';
    const label =
      ACTIVITY_RECURRENCE_OPTIONS.find((option) => option.value === activity.recurrence)?.label ??
      '';

    return activity.recurrenceInterval && activity.recurrenceInterval > 1
      ? `${label} (a cada ${activity.recurrenceInterval})`
      : label;
  }

  protected isOpen(activity: ActivityDto | null): boolean {
    return activity?.status === 'Open' || activity?.status === 'InProgress';
  }

  protected relatedItems(activity: ActivityDto): readonly {
    label: string;
    link: readonly unknown[];
  }[] {
    const items: { label: string; link: readonly unknown[] }[] = [];
    if (activity.opportunityId) {
      items.push({
        label: activity.opportunityTitle || 'Oportunidade vinculada',
        link: ['/app/opportunities', activity.opportunityId],
      });
    }
    if (activity.companyId) {
      items.push({
        label: activity.companyName || 'Empresa vinculada',
        link: ['/app/companies', activity.companyId],
      });
    }
    if (activity.contactId) {
      items.push({
        label: activity.contactName || 'Contato vinculado',
        link: ['/app/contacts', activity.contactId],
      });
    }
    if (activity.leadId) {
      items.push({
        label: activity.leadName || 'Lead vinculado',
        link: ['/app/leads', activity.leadId],
      });
    }
    return items;
  }

  protected start(): void {
    if (!this.id || this.activity()?.status !== 'Open') return;

    this.actionLoading.set(true);
    this.activities
      .start(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível iniciar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((activity) => {
        if (!activity) return;
        this.activity.set(activity);
        this.toasts.success('Atividade iniciada', 'Ela segue aberta na sua agenda.');
      });
  }

  /**
   * Conclui registrando o desfecho.
   *
   * O resultado é obrigatório na tela — a API aceita corpo vazio por compatibilidade, mas
   * concluir sem dizer como terminou grava a mesma linha para "o cliente topou" e "ninguém
   * atendeu", e a distinção não volta depois.
   */
  protected completeWith(decision: ConfirmDecision): void {
    this.completeOpen.set(false);
    if (!this.id || !this.isOpen(this.activity())) return;

    this.actionLoading.set(true);
    this.activities
      .complete(this.id, decision.reasonId as ActivityOutcome, decision.detail)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível concluir', 'Revise a atividade e tente novamente.');
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((activity) => {
        if (!activity) return;
        this.activity.set(activity);
        this.toasts.success('Atividade concluída', 'O resultado ficou registrado no histórico.');
      });
  }

  /** Cancelar não é excluir: a atividade continua consultável, com o motivo. */
  protected cancelWith(reason: string): void {
    this.cancelOpen.set(false);
    if (!this.id || !this.isOpen(this.activity())) return;

    this.actionLoading.set(true);
    this.activities
      .cancel(this.id, reason)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível cancelar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((activity) => {
        if (!activity) return;
        this.activity.set(activity);
        this.toasts.success('Atividade cancelada', 'Ela continua no histórico com o motivo.');
      });
  }

  protected deleteActivity(): void {
    this.deleteOpen.set(false);
    this.actionLoading.set(true);
    this.activities
      .delete(this.id)
      .pipe(
        map(() => true),
        catchError(() => {
          this.toasts.error('Não foi possível excluir', 'Tente novamente em instantes.');
          return of(false);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((deleted) => {
        if (!deleted) return;
        this.toasts.success(
          'Atividade excluída',
          'Ela saiu da agenda e foi preservada no histórico.',
        );
        void this.router.navigate(['/app/activities/my-agenda'], { replaceUrl: true });
      });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.activities
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a atividade.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((activity) => this.activity.set(activity));
  }
}
