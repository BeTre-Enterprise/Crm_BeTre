import {
  AfterViewInit,
  Component,
  ElementRef,
  EventEmitter,
  Input,
  OnChanges,
  Output,
  ViewChild,
} from '@angular/core';

import type {
  OpportunityBoardColumnDto,
  OpportunityBoardItemDto,
} from '../../models/opportunities.models';
import { KanbanColumn } from '../kanban-column/kanban-column';

@Component({
  selector: 'app-kanban-board',
  imports: [KanbanColumn],
  templateUrl: './kanban-board.html',
  styleUrl: './kanban-board.scss',
})
export class KanbanBoard implements AfterViewInit, OnChanges {
  @ViewChild('track') private track?: ElementRef<HTMLElement>;

  @Input() columns: readonly OpportunityBoardColumnDto[] = [];
  @Input() canMove = false;
  @Input() draggingItem: OpportunityBoardItemDto | null = null;

  @Output() moveRequested = new EventEmitter<{
    item: OpportunityBoardItemDto;
    currentStageId: string | null;
  }>();

  @Output() dragStarted = new EventEmitter<OpportunityBoardItemDto>();
  @Output() dragEnded = new EventEmitter<void>();
  @Output() dropped = new EventEmitter<{ opportunityId: string; stageId: string }>();

  protected sortedColumns(): readonly OpportunityBoardColumnDto[] {
    return [...this.columns].sort((left, right) => (left.sortOrder ?? 0) - (right.sortOrder ?? 0));
  }

  ngAfterViewInit(): void {
    this.revealFirstColumnWithCards();
  }

  ngOnChanges(): void {
    this.revealFirstColumnWithCards();
  }

  /**
   * Abre o board na primeira etapa que tem card.
   *
   * O funil comeca por etapas de topo que costumam estar vazias, entao o board carregava
   * mostrando tres colunas "Sem oportunidades" enquanto o cabecalho anunciava sete negocios
   * abertos e R$ 568 mil em pipeline - todos fora da tela, a direita, sem nada indicando que
   * houvesse mais colunas. Rolar ate a primeira coluna com conteudo faz a tela abrir no
   * assunto, sem esconder nem reordenar etapa nenhuma: as vazias continuam la, a esquerda.
   *
   * `scroll-behavior: auto` explicito porque isto e posicionamento inicial, nao navegacao -
   * animar a rolagem na carga daria a impressao de que a tela se mexeu sozinha.
   */
  private revealFirstColumnWithCards(): void {
    const track = this.track?.nativeElement;
    if (!track) return;

    const columns = this.sortedColumns();
    const target = columns.findIndex((column) => (column.items?.length ?? 0) > 0);
    if (target <= 0) return;

    queueMicrotask(() => {
      const lanes = track.querySelectorAll<HTMLElement>('app-kanban-column');
      const lane = lanes[target];
      if (!lane) return;
      track.scrollTo({ left: lane.offsetLeft - track.offsetLeft, behavior: 'auto' });
    });
  }
}
