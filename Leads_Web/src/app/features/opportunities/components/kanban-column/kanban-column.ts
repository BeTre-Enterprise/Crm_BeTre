import { Component, EventEmitter, Input, Output, inject, signal } from '@angular/core';
import { Router } from '@angular/router';

import { EmptyState } from '@shared/ui/states/empty-state';
import { MoneyValue } from '@shared/ui/value/money-value';

import type {
  OpportunityBoardColumnDto,
  OpportunityBoardItemDto,
} from '../../models/opportunities.models';
import { OpportunityBoardCard } from '../opportunity-board-card/opportunity-board-card';
import { stageColorVar } from '@shared/theme/stage-color';

@Component({
  selector: 'app-kanban-column',
  imports: [EmptyState, MoneyValue, OpportunityBoardCard],
  templateUrl: './kanban-column.html',
  styleUrl: './kanban-column.scss',
})
export class KanbanColumn {
  private readonly router = inject(Router);

  @Input({ required: true }) column!: OpportunityBoardColumnDto;
  @Input() canMove = false;
  /** O negócio que está sendo arrastado agora, para a coluna saber se é destino possível. */
  @Input() draggingItem: OpportunityBoardItemDto | null = null;

  @Output() moveRequested = new EventEmitter<{
    item: OpportunityBoardItemDto;
    currentStageId: string | null;
  }>();

  @Output() dragStarted = new EventEmitter<OpportunityBoardItemDto>();
  @Output() dragEnded = new EventEmitter<void>();

  /** Um negócio caiu nesta coluna: a página decide o que fazer com o comando. */
  @Output() dropped = new EventEmitter<{ opportunityId: string; stageId: string }>();

  /** Verdadeiro enquanto o cartão arrastado está sobre esta coluna. */
  protected readonly isDropTarget = signal(false);

  protected items(): readonly OpportunityBoardItemDto[] {
    return this.column.items ?? [];
  }

  /**
   * Quantos negócios a coluna tem ao todo.
   *
   * Não é `items().length`: as colunas vêm paginadas, e contar os cartões devolvidos faria o
   * board dizer "20" para uma etapa com 137 negócios.
   */
  protected totalCount(): number {
    return this.column.totalCount ?? this.column.metrics?.count ?? this.items().length;
  }

  /** A coluna de origem não é destino: soltar o cartão onde ele já está não é um comando. */
  protected canAcceptDrop(): boolean {
    const dragging = this.draggingItem;
    return this.canMove && dragging !== null && dragging.stageId !== this.column.stageId;
  }

  protected onDragOver(event: DragEvent): void {
    if (!this.canAcceptDrop()) return;

    // Sem o preventDefault o navegador recusa o drop, e o cartão volta sem explicação.
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
    this.isDropTarget.set(true);
  }

  protected onDragLeave(): void {
    this.isDropTarget.set(false);
  }

  protected onDrop(event: DragEvent): void {
    this.isDropTarget.set(false);
    if (!this.canAcceptDrop()) return;

    event.preventDefault();
    const opportunityId = event.dataTransfer?.getData('text/plain') || this.draggingItem?.id;
    const stageId = this.column.stageId;
    if (!opportunityId || !stageId) return;

    this.dropped.emit({ opportunityId, stageId });
  }

  /**
   * A cor vem da ETAPA, nao da posicao dela no board.
   *
   * Antes era um indice de coluna: reordenar o funil em Referencias comerciais trocava a cor de
   * todas as etapas, e a lista - que nao conhece posicao nenhuma - nao tinha como reproduzir a
   * mesma cor. Derivando do `stageId`, a etapa carrega a propria identidade para qualquer tela.
   */
  protected stageColor(): string {
    return stageColorVar(this.column.sortOrder);
  }

  /**
   * O ponderado da coluna, como o servidor calculou.
   *
   * Era somado aqui, sobre os cartões visíveis. Com colunas paginadas isso passaria a somar
   * uma amostra e chamá-la de total — e o número divergiria do relatório oficial.
   */
  protected weightedValue(): number {
    return this.column.metrics?.weightedValueTotal ?? 0;
  }

  protected addOpportunity(): void {
    const stageId = this.column.stageId;
    void this.router.navigate(['/app/opportunities/new'], {
      queryParams: stageId ? { stageId } : {},
    });
  }

  protected weightedText(): string {
    const v = this.weightedValue();
    if (v >= 1_000_000) {
      return (v / 1_000_000).toFixed(1) + 'M pond.';
    }
    if (v >= 1_000) {
      return Math.round(v / 1_000) + 'K pond.';
    }
    return 'R$ ' + Math.round(v) + ' pond.';
  }
}
