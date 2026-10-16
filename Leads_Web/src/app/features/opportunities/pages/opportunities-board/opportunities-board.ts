import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, HostListener, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ViewportService } from '@core/layout/viewport.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { MoneyValue } from '@shared/ui/value/money-value';
import { LatestRequest } from '@shared/utils/latest-request';

import { KanbanBoard } from '../../components/kanban-board/kanban-board';
import { PipelineStageList } from '../../components/pipeline-stage-list/pipeline-stage-list';
import { MoveStageDialog } from '../../components/move-stage-dialog/move-stage-dialog';
import type {
  OpportunityBoardDto,
  OpportunityBoardFilters,
  OpportunityBoardItemDto,
  OpportunityCategoryDto,
} from '../../models/opportunities.models';
import { OpportunitiesService } from '../../services/opportunities.service';
import { PageHeader } from '@shared/ui/page-header/page-header';

type DateRangeFilter = 'all' | 'overdue' | 'this-month' | '30-days' | '90-days';

/** Quantos cartões cada coluna carrega. As métricas continuam cobrindo o pipeline inteiro. */
const COLUMN_LIMIT = 25;

/**
 * O pipeline como quadro de trabalho.
 *
 * A tela filtrava dono, categoria e data em memória sobre o board inteiro, e somava o
 * ponderado no cliente. Com as colunas paginadas pelo servidor (Leads_API#45), filtrar aqui
 * passaria a esconder cartões sem avisar — e o total continuaria contando o que a tela não
 * mostra. Todo filtro agora é parâmetro da chamada, e todo total vem calculado.
 *
 * Mover ganhou arrasto, com uma condição: o comando é o mesmo do menu. Arrastar é mais
 * rápido para quem usa mouse; para quem usa teclado ou leitor de tela, "Mover" no cartão
 * continua sendo o caminho inteiro, e não um atalho de segunda classe.
 */
@Component({
  selector: 'app-opportunities-board-page',
  imports: [EmptyState, ErrorState, KanbanBoard, LoadingState, MoneyValue, MoveStageDialog, PageHeader, PipelineStageList, RouterLink],
  templateUrl: './opportunities-board.html',
  styleUrl: './opportunities-board.scss',
})
export class OpportunitiesBoardPage {
  private readonly opportunitiesSvc = inject(OpportunitiesService);
  private readonly users = inject(UsersLookupService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly viewport = inject(ViewportService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly board = signal<OpportunityBoardDto | null>(null);
  protected readonly loading = signal(true);
  protected readonly moving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly selected = signal<{
    item: OpportunityBoardItemDto;
    currentStageId: string | null;
  } | null>(null);

  /** O cartão em movimento agora, para a coluna de destino se anunciar. */
  protected readonly draggingItem = signal<OpportunityBoardItemDto | null>(null);

  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);
  protected readonly categoryOptions = signal<readonly OpportunityCategoryDto[]>([]);

  // ── Filtros, todos enviados ao servidor ──────────────────────
  protected readonly onlyMine = signal(false);
  protected readonly onlyStalled = signal(false);
  protected readonly onlyWithoutNextStep = signal(false);
  protected readonly selectedOwner = signal<string | null>(null);
  protected readonly selectedCategory = signal<string | null>(null);
  protected readonly selectedDateRange = signal<DateRangeFilter>('all');

  protected readonly ownerFilterOpen = signal(false);
  protected readonly categoryFilterOpen = signal(false);
  protected readonly closeDateFilterOpen = signal(false);

  protected readonly dateRangeOptions: { val: DateRangeFilter; label: string }[] = [
    { val: 'overdue', label: 'Atrasados' },
    { val: 'this-month', label: 'Este mês' },
    { val: '30-days', label: 'Próx. 30 dias' },
    { val: '90-days', label: 'Próx. 90 dias' },
  ];

  protected readonly dateRangeLabels: Record<DateRangeFilter, string> = {
    all: 'Fechamento',
    overdue: 'Atrasados',
    'this-month': 'Este mês',
    '30-days': 'Próx. 30 dias',
    '90-days': 'Próx. 90 dias',
  };

  protected readonly columns = computed(() => this.board()?.columns ?? []);
  protected readonly summary = computed(() => this.board()?.summary ?? null);

  /**
   * Em tela estreita o board vira uma etapa por vez.
   *
   * Não é o mesmo board com scroll horizontal: atravessar cinco colunas com o polegar para
   * achar um negócio é pior do que escolher a etapa e ler uma lista. Os dados, os filtros e
   * a chamada são os mesmos — o que muda é o arranjo.
   */
  protected readonly isCompact = this.viewport.isCompact;

  /** A etapa aberta na visão compacta. Vive na URL para o link levar a pessoa até ela. */
  protected readonly selectedStageId = signal<string | null>(null);

  protected readonly selectedColumn = computed(() => {
    const columns = this.columns();
    if (columns.length === 0) return null;

    const selected = this.selectedStageId();
    return columns.find((column) => column.stageId === selected) ?? columns[0];
  });

  protected readonly totalCount = computed(() => this.summary()?.totalCount ?? 0);
  protected readonly expectedTotal = computed(() => this.summary()?.expectedValueTotal ?? 0);
  protected readonly pipelineWeighted = computed(() => this.summary()?.weightedValueTotal ?? 0);
  protected readonly stalledCount = computed(() => this.summary()?.stalledCount ?? 0);
  protected readonly withoutNextStepCount = computed(
    () => this.summary()?.withoutNextStepCount ?? 0,
  );

  protected readonly ticketMedio = computed(() => {
    const count = this.totalCount();
    return count > 0 ? this.expectedTotal() / count : 0;
  });

  protected readonly hasFilters = computed(
    () =>
      this.onlyMine() ||
      this.onlyStalled() ||
      this.onlyWithoutNextStep() ||
      this.selectedOwner() !== null ||
      this.selectedCategory() !== null ||
      this.selectedDateRange() !== 'all',
  );

  protected readonly selectedOwnerLabel = computed(() => {
    const id = this.selectedOwner();
    if (!id) return 'Responsável';
    return this.ownerOptions().find((owner) => owner.id === id)?.label ?? 'Responsável';
  });

  protected readonly selectedCategoryLabel = computed(() => {
    const id = this.selectedCategory();
    if (!id) return 'Categoria';
    return this.categoryOptions().find((category) => category.id === id)?.name ?? 'Categoria';
  });

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.opportunitiesSvc
      .categories(true)
      .pipe(
        catchError(() => of([] as readonly OpportunityCategoryDto[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((categories) => this.categoryOptions.set(categories));

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.selectedStageId.set(params.get('stage'));
    });

    this.load();
  }

  /** Trocar de etapa muda a URL: o link compartilhado abre na etapa certa. */
  protected selectStage(stageId: string): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { stage: stageId },
      queryParamsHandling: 'merge',
    });
  }

  @HostListener('document:click', ['$event'])
  closeDropdowns(event: MouseEvent): void {
    const target = event.target as Element;
    if (target.closest('.board-filter-group')) return;
    this.ownerFilterOpen.set(false);
    this.categoryFilterOpen.set(false);
    this.closeDateFilterOpen.set(false);
  }

  protected toggleOwnerFilter(): void {
    this.ownerFilterOpen.update((open) => !open);
    this.categoryFilterOpen.set(false);
    this.closeDateFilterOpen.set(false);
  }

  protected toggleCategoryFilter(): void {
    this.categoryFilterOpen.update((open) => !open);
    this.ownerFilterOpen.set(false);
    this.closeDateFilterOpen.set(false);
  }

  protected toggleDateFilter(): void {
    this.closeDateFilterOpen.update((open) => !open);
    this.ownerFilterOpen.set(false);
    this.categoryFilterOpen.set(false);
  }

  protected selectOwner(id: string | null): void {
    this.selectedOwner.set(id);
    this.ownerFilterOpen.set(false);
    this.load();
  }

  protected selectCategory(id: string | null): void {
    this.selectedCategory.set(id);
    this.categoryFilterOpen.set(false);
    this.load();
  }

  protected setDateRange(range: DateRangeFilter): void {
    this.selectedDateRange.set(range);
    this.closeDateFilterOpen.set(false);
    this.load();
  }

  protected toggleMine(): void {
    this.onlyMine.update((value) => !value);
    this.load();
  }

  protected toggleStalled(): void {
    this.onlyStalled.update((value) => !value);
    this.load();
  }

  protected toggleWithoutNextStep(): void {
    this.onlyWithoutNextStep.update((value) => !value);
    this.load();
  }

  protected clearFilters(): void {
    this.onlyMine.set(false);
    this.onlyStalled.set(false);
    this.onlyWithoutNextStep.set(false);
    this.selectedOwner.set(null);
    this.selectedCategory.set(null);
    this.selectedDateRange.set('all');
    this.load();
  }

  /** Uma leitura do quadro por vez — ver `LatestRequest`. */
  private readonly boardRequest = new LatestRequest<OpportunityBoardDto | null>(
    this.destroyRef,
    (board) => {
      this.board.set(board);
      this.loading.set(false);
    },
  );

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.boardRequest.run(() =>
      this.opportunitiesSvc.board(this.filters()).pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o pipeline.');
          return of(null);
        }),
      ),
    );
  }

  protected openMove(event: {
    item: OpportunityBoardItemDto;
    currentStageId: string | null;
  }): void {
    if (!this.auth.can('opportunities.move-stage')) return;
    this.selected.set(event);
  }

  protected cancelMove(): void {
    this.selected.set(null);
  }

  /** O caminho do menu: confirma, aceita motivo e usa o mesmo comando do arrasto. */
  protected moveStage(event: { stageId: string; reason: string | null }): void {
    const item = this.selected()?.item;
    if (!item?.id) return;

    this.selected.set(null);
    this.commitMove(item, event.stageId, event.reason);
  }

  protected onDragStarted(item: OpportunityBoardItemDto): void {
    this.draggingItem.set(item);
  }

  protected onDragEnded(): void {
    this.draggingItem.set(null);
  }

  /** O caminho do arrasto: mesmo comando, sem motivo — quem quiser explicar usa o menu. */
  protected onDropped(event: { opportunityId: string; stageId: string }): void {
    const item = this.columns()
      .flatMap((column) => column.items ?? [])
      .find((candidate) => candidate.id === event.opportunityId);

    this.draggingItem.set(null);
    if (!item) return;

    this.commitMove(item, event.stageId, null);
  }

  /**
   * Move o cartão na tela antes da resposta, e o devolve se ela não vier.
   *
   * A troca otimista existe porque arrastar e ver o cartão parado é pior do que não arrastar.
   * O que ela não pode fazer é sobreviver a um erro: em conflito, a tela recarrega e explica,
   * em vez de mostrar um estado que o servidor recusou.
   */
  private commitMove(item: OpportunityBoardItemDto, stageId: string, reason: string | null): void {
    if (!item.id || item.stageId === stageId) return;

    const snapshot = this.board();
    this.applyOptimisticMove(item, stageId);
    this.moving.set(true);

    this.opportunitiesSvc
      .moveStage(item.id, { stageId, reason })
      .pipe(
        finalize(() => this.moving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Etapa atualizada', 'A oportunidade foi movimentada no board.');

          // Recarrega mesmo com sucesso: mover muda contagem, ponderado e aging da coluna, e
          // o board mostraria números velhos ao lado de um cartão novo.
          this.load();
        },
        error: (error: unknown) => {
          this.board.set(snapshot);

          if (error instanceof HttpErrorResponse && error.status === 409) {
            this.toasts.error(
              'Alguém moveu antes',
              'Esta oportunidade mudou enquanto você trabalhava. Recarregamos o board com o estado atual.',
            );
            this.load();
            return;
          }

          this.toasts.error('Não foi possível mover', 'Revise a transição ou tente novamente.');
        },
      });
  }

  private applyOptimisticMove(item: OpportunityBoardItemDto, stageId: string): void {
    const current = this.board();
    if (!current) return;

    this.board.set({
      ...current,
      columns: (current.columns ?? []).map((column) => {
        if (column.stageId === item.stageId) {
          return { ...column, items: (column.items ?? []).filter((x) => x.id !== item.id) };
        }

        if (column.stageId === stageId) {
          return { ...column, items: [{ ...item, stageId }, ...(column.items ?? [])] };
        }

        return column;
      }),
    });
  }

  private filters(): OpportunityBoardFilters {
    const range = this.dateRange();

    return {
      mine: this.onlyMine() || undefined,
      stalled: this.onlyStalled() || undefined,
      withoutNextActivity: this.onlyWithoutNextStep() || undefined,
      ownerId: this.selectedOwner() ?? undefined,
      categoryId: this.selectedCategory() ?? undefined,
      closeDateOverdue: range.overdue || undefined,
      closeDateFrom: range.from,
      closeDateTo: range.to,
      columnLimit: COLUMN_LIMIT,
    };
  }

  /** Traduz o atalho de período para a janela que o servidor entende. */
  private dateRange(): { from?: string; to?: string; overdue: boolean } {
    const range = this.selectedDateRange();
    if (range === 'all') return { overdue: false };
    if (range === 'overdue') return { overdue: true };

    const today = new Date();
    today.setHours(0, 0, 0, 0);

    if (range === 'this-month') {
      const first = new Date(today.getFullYear(), today.getMonth(), 1);
      const last = new Date(today.getFullYear(), today.getMonth() + 1, 0);
      return { from: first.toISOString(), to: last.toISOString(), overdue: false };
    }

    const days = range === '30-days' ? 30 : 90;
    const limit = new Date(today);
    limit.setDate(limit.getDate() + days);
    return { from: today.toISOString(), to: limit.toISOString(), overdue: false };
  }
}
