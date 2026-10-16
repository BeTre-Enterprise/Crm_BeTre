import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type { OpportunityOverview } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { EmptyState } from '@shared/ui/states/empty-state';
import { MoneyValue } from '@shared/ui/value/money-value';
import { EntityAttachmentsPanel } from '@shared/entity-context/components/entity-attachments-panel/entity-attachments-panel';
import { EntityNotesPanel } from '@shared/entity-context/components/entity-notes-panel/entity-notes-panel';
import { EntityTimelinePanel } from '@shared/entity-context/components/entity-timeline-panel/entity-timeline-panel';
import type { EntityContext } from '@shared/entity-context/models/entity-context.model';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';

import type { ReferenceCatalogItem } from '@features/admin-reference-catalogs/models/reference-catalog.models';
import { ReferenceCatalogsService } from '@features/admin-reference-catalogs/services/reference-catalogs.service';

import {
  type MarkLostDecision,
  MarkLostDialog,
} from '../../components/mark-lost-dialog/mark-lost-dialog';
import { MarkWonDialog } from '../../components/mark-won-dialog/mark-won-dialog';
import { MoveStageDialog } from '../../components/move-stage-dialog/move-stage-dialog';
import { OpportunityStageBadge } from '../../components/opportunity-stage-badge/opportunity-stage-badge';
import { OpportunityStatusBadge } from '../../components/opportunity-status-badge/opportunity-status-badge';
import {
  OpportunityTabs,
  isOpportunityTab,
  type OpportunityTab,
} from '../../components/opportunity-tabs/opportunity-tabs';
import { StageHistory, type StageHistoryEntry } from '../../components/stage-history/stage-history';
import { OpportunitiesService } from '../../services/opportunities.service';
import { ConcurrencyConflictService } from '@core/errors/concurrency-conflict.service';

/**
 * O negócio como área de trabalho.
 *
 * A tela empilhava resumo, histórico, timeline, notas e anexos numa coluna só, e o que ela
 * não dizia era justamente o que se pergunta olhando um negócio: quanto vale ponderado pela
 * chance real, há quanto tempo ele está parado nesta etapa, o que já foi proposto e qual é a
 * próxima ação. Estimativa e proposta ficavam em outra tela, e a ida e volta era constante.
 *
 * Agora a primeira pintura vem de uma resposta só (`/opportunities/{id}/overview`), e as
 * seções seguem a execução do negócio. Ganho e perdido não esvaziam a tela: viram contexto
 * histórico, com o motivo estruturado à vista.
 */
@Component({
  selector: 'app-opportunity-detail-page',
  imports: [
    ConfirmDialog,
    DateTimePipe,
    DateValuePipe,
    EmptyState,
    EntityAttachmentsPanel,
    EntityNotesPanel,
    EntityTimelinePanel,
    ErrorState,
    CanDirective,
    LoadingState,
    MarkLostDialog,
    MarkWonDialog,
    MoneyValue,
    MoveStageDialog,
    OpportunityStageBadge,
    OpportunityStatusBadge,
    OpportunityTabs,
    RouterLink,
    StageHistory,
  ],
  templateUrl: './opportunity-detail.html',
  styleUrl: './opportunity-detail.scss',
})
export class OpportunityDetailPage {
  private readonly opportunities = inject(OpportunitiesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly concurrencyConflicts = inject(ConcurrencyConflictService);
  private readonly toasts = inject(ToastService);
  private readonly users = inject(UsersLookupService);
  protected readonly auth = inject(AuthService);
  private readonly referenceCatalogs = inject(ReferenceCatalogsService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly overview = signal<OpportunityOverview | null>(null);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly moveOpen = signal(false);
  protected readonly wonOpen = signal(false);
  protected readonly lostOpen = signal(false);
  protected readonly lossReasons = signal<readonly ReferenceCatalogItem[]>([]);
  protected readonly deleteOpen = signal(false);
  protected readonly moreActionsOpen = signal(false);

  /** A aba ativa vive na URL: "manda o link das propostas desse negócio" é um pedido normal. */
  protected readonly activeTab = signal<OpportunityTab>('summary');

  protected readonly metrics = computed(() => this.overview()?.metrics ?? null);
  protected readonly isOpen = computed(() => this.overview()?.status === 'Open');

  /**
   * Quem moveu cada etapa.
   *
   * O overview traz o id de quem movimentou; o nome vem do mesmo lookup que a tela já usa
   * para responsáveis. Sem isso, o histórico responde "quando" e não responde "quem".
   */
  protected readonly stageSteps = computed<readonly StageHistoryEntry[]>(() =>
    (this.overview()?.stageHistory ?? []).map((step) => ({
      ...step,
      actorLabel: step.changedByUserId ? this.ownerLabel(step.changedByUserId) : 'Sistema',
    })),
  );

  protected readonly entityContext = computed<EntityContext>(() => ({
    entityType: 'Opportunity',
    entityId: this.id,
    label: this.overview()?.title,
  }));

  constructor() {
    // Conflito de edição concorrente recarrega apenas este registro, sem descartar
    // o restante do estado da tela (Leads_Web#1).
    this.concurrencyConflicts.registerReloader(() => this.reload(), this.destroyRef);

    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const tab = params.get('tab');
      this.activeTab.set(isOpportunityTab(tab) ? tab : 'summary');
    });

    this.reload();

    // Só motivos ativos: um motivo inativado continua explicando as perdas antigas, mas
    // não deve ser oferecido em fechamento novo.
    this.referenceCatalogs
      .list('opportunity-loss-reasons', true)
      .pipe(
        catchError(() => of([] as readonly ReferenceCatalogItem[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((reasons) => this.lossReasons.set(reasons));
  }

  protected reload(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.opportunities
      .overview(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a oportunidade.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((overview) => this.overview.set(overview));
  }

  protected switchTab(tab: OpportunityTab): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { tab: tab === 'summary' ? null : tab },
      queryParamsHandling: 'merge',
    });
  }

  protected ownerLabel(ownerId: string | null | undefined): string {
    if (!ownerId) return 'Sem responsável';

    return (
      this.ownerOptions().find((owner) => owner.id === ownerId)?.label ??
      'Responsável não encontrado'
    );
  }

  protected probabilityPercent(value: number | null | undefined): number {
    if (value === null || value === undefined || Number.isNaN(Number(value))) return 0;

    const raw = Number(value);
    const ratio = raw > 1 ? raw / 100 : raw;
    return Math.round(Math.min(1, Math.max(0, ratio)) * 100);
  }

  /** Quanto tempo o negócio está parado onde está — a pergunta que decide o próximo toque. */
  protected stageDwellLabel(): string {
    const days = this.metrics()?.daysInCurrentStage ?? 0;
    if (days <= 0) return 'Entrou hoje na etapa';
    if (days === 1) return 'Há 1 dia nesta etapa';
    return `Há ${days} dias nesta etapa`;
  }

  protected nextActivityLabel(): string {
    const moment = this.metrics()?.nextActivityAt;
    if (!moment) return 'Nada agendado';

    const days = this.daysSince(moment);
    if (days > 0) return `Atrasada há ${days} dia(s)`;
    if (days === 0) return 'Hoje';

    return new Date(moment).toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' });
  }

  protected moveStage(event: { stageId: string; reason: string | null }): void {
    this.opportunities
      .moveStage(this.id, event)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.moveOpen.set(false);
        this.toasts.success('Etapa atualizada', 'A oportunidade foi movimentada no pipeline.');
        // Recarrega o overview inteiro: mudar de etapa muda o histórico, o tempo em etapa e
        // o forecast ponderado, não só o nome da etapa.
        this.reload();
      });
  }

  protected markWon(wonValue: number | null): void {
    this.opportunities
      .markWon(this.id, { wonValue })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.wonOpen.set(false);
        this.toasts.success('Oportunidade ganha', 'Fechamento registrado com sucesso.');
        this.reload();
      });
  }

  protected markLost(decision: MarkLostDecision): void {
    this.opportunities
      .markLost(this.id, { lossReasonId: decision.lossReasonId, reason: decision.reason || null })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.lostOpen.set(false);
        this.toasts.success('Oportunidade perdida', 'Motivo de perda registrado.');
        this.reload();
      });
  }

  protected reopen(): void {
    this.opportunities
      .reopen(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.moreActionsOpen.set(false);
        this.toasts.success('Oportunidade reaberta', 'Ela voltou ao pipeline ativo.');
        this.reload();
      });
  }

  protected toggleMoreActions(): void {
    this.moreActionsOpen.update((open) => !open);
  }

  protected deleteOpportunity(): void {
    this.opportunities
      .delete(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.toasts.success(
          'Oportunidade excluída',
          'O registro saiu das listas e foi preservado no histórico.',
        );
        void this.router.navigate(['/app/opportunities']);
      });
  }

  protected recurrenceLabel(value: string | null | undefined): string {
    return (
      {
        OneTime: 'Valor único',
        Daily: 'Diário',
        Weekly: 'Semanal',
        Monthly: 'Mensal',
        Quarterly: 'Trimestral',
        SemiAnnual: 'Semestral',
        Annual: 'Anual',
      }[value ?? 'OneTime'] ?? 'Valor único'
    );
  }

  private daysSince(value: string): number {
    const moment = new Date(value);
    if (Number.isNaN(moment.getTime())) return 0;

    const today = new Date();
    return Math.floor(
      (new Date(today.getFullYear(), today.getMonth(), today.getDate()).getTime() -
        new Date(moment.getFullYear(), moment.getMonth(), moment.getDate()).getTime()) /
        86_400_000,
    );
  }
}
