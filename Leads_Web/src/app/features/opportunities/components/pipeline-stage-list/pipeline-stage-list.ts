import { Component, EventEmitter, Input, Output } from '@angular/core';

import { MoneyValue } from '@shared/ui/value/money-value';
import { EmptyState } from '@shared/ui/states/empty-state';

import { OpportunityBoardCard } from '../opportunity-board-card/opportunity-board-card';
import type {
  OpportunityBoardColumnDto,
  OpportunityBoardItemDto,
} from '../../models/opportunities.models';

/**
 * O pipeline em tela estreita: uma etapa por vez.
 *
 * O Kanban horizontal funciona no desktop e vira um corredor no celular — atravessar cinco
 * colunas com o polegar para achar um negócio é pior do que escolher a etapa e ler a lista
 * dela. Nada aqui depende de arrastar: mover é um botão no cartão, que abre o mesmo diálogo.
 *
 * Os dados são os mesmos do board; este componente só rearranja o que já veio.
 */
@Component({
  selector: 'app-pipeline-stage-list',
  imports: [EmptyState, MoneyValue, OpportunityBoardCard],
  templateUrl: './pipeline-stage-list.html',
  styleUrl: './pipeline-stage-list.scss',
})
export class PipelineStageList {
  @Input() columns: readonly OpportunityBoardColumnDto[] = [];
  @Input() selectedColumn: OpportunityBoardColumnDto | null = null;
  @Input() canMove = false;

  @Output() readonly stageSelected = new EventEmitter<string>();
  @Output() readonly moveRequested = new EventEmitter<{
    item: OpportunityBoardItemDto;
    currentStageId: string | null;
  }>();

  protected sortedColumns(): readonly OpportunityBoardColumnDto[] {
    return [...this.columns].sort((left, right) => (left.sortOrder ?? 0) - (right.sortOrder ?? 0));
  }

  protected items(): readonly OpportunityBoardItemDto[] {
    return this.selectedColumn?.items ?? [];
  }

  /** O total da etapa, e não o número de cartões carregados. */
  protected totalOf(column: OpportunityBoardColumnDto): number {
    return column.totalCount ?? column.metrics?.count ?? column.items?.length ?? 0;
  }

  protected isSelected(column: OpportunityBoardColumnDto): boolean {
    return column.stageId === this.selectedColumn?.stageId;
  }

  protected hiddenCount(): number {
    const column = this.selectedColumn;
    if (!column) return 0;

    return Math.max(0, this.totalOf(column) - this.items().length);
  }
}
