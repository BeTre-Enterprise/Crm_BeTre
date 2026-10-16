import { Component, EventEmitter, Input, Output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { MoneyPipe } from '@shared/pipes/money.pipe';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';

import type { OpportunityBoardItemDto } from '../../models/opportunities.models';
import { Meter } from '@shared/ui/meter/meter';

/**
 * O cartão de um negócio no board.
 *
 * O cartão responde, em ordem: qual negócio, de quem é a conta, quanto vale, com que chance,
 * quando fecha e se ele parou de andar. Metadado secundário fica de fora — um cartão que
 * mostra tudo não destaca nada, e o board existe para ser lido de relance.
 */
@Component({
  selector: 'app-opportunity-board-card',
  imports: [Meter, MoneyPipe, OwnerAvatar, RouterLink],
  templateUrl: './opportunity-board-card.html',
  styleUrl: './opportunity-board-card.scss',
})
export class OpportunityBoardCard {
  @Input({ required: true }) item!: OpportunityBoardItemDto;
  @Input() canMove = false;

  /** Verdadeiro enquanto o cartão está sendo arrastado, para o board mostrar de onde ele saiu. */
  @Input() dragging = false;

  @Output() moveRequested = new EventEmitter<OpportunityBoardItemDto>();
  @Output() dragStarted = new EventEmitter<OpportunityBoardItemDto>();
  @Output() dragEnded = new EventEmitter<void>();

  protected probabilityPct(): number {
    const raw = Number(this.item.probability ?? 0);
    const ratio = raw > 1 ? raw / 100 : raw;
    return Math.round(Math.min(1, Math.max(0, ratio)) * 100);
  }

  protected daysToCloseText(): string {
    if (!this.item.expectedCloseDate) return 'sem data';
    const closeDate = new Date(this.item.expectedCloseDate);
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    closeDate.setHours(0, 0, 0, 0);
    const diffDays = Math.ceil((closeDate.getTime() - today.getTime()) / 86_400_000);
    if (diffDays < 0) return `venceu há ${Math.abs(diffDays)}d`;
    if (diffDays === 0) return 'fecha hoje';
    return `fecha em ${diffDays} dias`;
  }

  /** O fechamento previsto já passou e o negócio continua aberto. */
  protected isCloseDateOverdue(): boolean {
    if (!this.item.expectedCloseDate) return false;

    const closeDate = new Date(this.item.expectedCloseDate);
    if (Number.isNaN(closeDate.getTime())) return false;

    const today = new Date();
    today.setHours(0, 0, 0, 0);
    closeDate.setHours(0, 0, 0, 0);
    return closeDate.getTime() < today.getTime();
  }

  /**
   * Os avisos do cartão, em texto.
   *
   * Distinguir negócio parado só pela cor da borda deixa de fora quem não enxerga a
   * diferença — e também quem está de relance: um rótulo curto responde na hora o que uma
   * borda vermelha só sugere.
   */
  protected alerts(): readonly {
    key: string;
    label: string;
    tone: 'stalled' | 'overdue' | 'idle';
  }[] {
    const alerts: { key: string; label: string; tone: 'stalled' | 'overdue' | 'idle' }[] = [];

    if (this.item.isStalled) {
      alerts.push({
        key: 'stalled',
        label: `Parado há ${this.item.daysInStage ?? 0}d`,
        tone: 'stalled',
      });
    }

    if (this.isCloseDateOverdue()) {
      alerts.push({ key: 'overdue', label: 'Fechamento vencido', tone: 'overdue' });
    }

    if (this.item.hasNoNextStep) {
      alerts.push({ key: 'no-next-step', label: 'Sem próxima ação', tone: 'idle' });
    }

    return alerts;
  }

  protected requestMove(): void {
    this.moveRequested.emit(this.item);
  }

  protected onDragStart(event: DragEvent): void {
    if (!this.canMove || !this.item.id) {
      event.preventDefault();
      return;
    }

    // O id vai no payload porque o drop acontece em outro componente: sem ele, a coluna de
    // destino saberia que algo caiu e não qual negócio.
    event.dataTransfer?.setData('text/plain', this.item.id);
    if (event.dataTransfer) event.dataTransfer.effectAllowed = 'move';

    this.dragStarted.emit(this.item);
  }

  protected onDragEnd(): void {
    this.dragEnded.emit();
  }
}
