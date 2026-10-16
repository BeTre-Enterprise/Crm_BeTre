import { Component, Input } from '@angular/core';

import type { LeadPriority } from '@core/api/generated';
import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';

/**
 * A prioridade escolhida por uma pessoa.
 *
 * Fica visualmente separada do status porque responde outra pergunta: status diz onde o
 * lead está, prioridade diz o quanto ele importa. Mostrar as duas com a mesma cara obriga
 * quem lê a decidir qual das duas está vendo.
 */
@Component({
  selector: 'app-lead-priority-badge',
  imports: [StatusPill],
  template: `<app-status-pill [label]="label" [tone]="tone" />`,
})
export class LeadPriorityBadge {
  @Input() priority: LeadPriority | null | undefined = null;

  protected get label(): string {
    return LEAD_PRIORITY_LABELS[this.priority ?? 'Normal'];
  }

  protected get tone(): StatusPillTone {
    switch (this.priority) {
      case 'Urgent':
        return 'danger';
      case 'High':
        return 'warning';
      case 'Low':
        return 'muted';
      default:
        return 'brand';
    }
  }
}

export const LEAD_PRIORITY_LABELS: Readonly<Record<LeadPriority, string>> = {
  Low: 'Baixa',
  Normal: 'Normal',
  High: 'Alta',
  Urgent: 'Urgente',
};

/** Da mais urgente para a menos: a ordem em que a fila se lê. */
export const LEAD_PRIORITIES: readonly LeadPriority[] = ['Urgent', 'High', 'Normal', 'Low'];
