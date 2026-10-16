import { Component, Input } from '@angular/core';
import { RouterLink } from '@angular/router';

import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';

import {
  WORK_QUEUE_SEVERITY_LABELS,
  WORK_QUEUE_TYPE_LABELS,
  type WorkQueueItemDto,
  type WorkQueueSeverity,
} from '../../models/dashboard.models';

/**
 * A fila de trabalho, como lista de itens acionáveis.
 *
 * Cada linha responde três perguntas na ordem em que elas aparecem na cabeça de quem
 * trabalha: **o quê** (título e contexto), **por quê** (o motivo que a API escreveu) e
 * **e agora** (o botão, com o verbo da ação, não um "Abrir" genérico).
 *
 * A ordem é a que veio do servidor. Reordenar aqui faria a primeira página deixar de ser
 * "o mais urgente" e passar a ser "o mais urgente entre os vinte que couberam".
 */
@Component({
  selector: 'app-work-queue-list',
  imports: [RouterLink, StatusPill],
  templateUrl: './work-queue-list.html',
  styleUrl: './work-queue-list.scss',
})
export class WorkQueueList {
  @Input({ required: true }) items: readonly WorkQueueItemDto[] = [];

  protected typeLabel(item: WorkQueueItemDto): string {
    return item.type ? WORK_QUEUE_TYPE_LABELS[item.type].label : 'Pendência';
  }

  protected actionLabel(item: WorkQueueItemDto): string {
    return item.type ? WORK_QUEUE_TYPE_LABELS[item.type].action : 'Abrir';
  }

  protected severityLabel(severity: WorkQueueSeverity | undefined): string {
    return severity ? WORK_QUEUE_SEVERITY_LABELS[severity] : '';
  }

  protected severityTone(severity: WorkQueueSeverity | undefined): StatusPillTone {
    switch (severity) {
      case 'Critical':
        return 'danger';
      case 'High':
        return 'warning';
      case 'Medium':
        return 'brand';
      default:
        return 'neutral';
    }
  }

  /**
   * O contexto mínimo: de quem é o item.
   *
   * Empresa e negócio bastam para reconhecer a linha. Colocar contato, lead e etapa junto
   * transformaria a fila em um relatório, e o objetivo é decidir o próximo clique.
   */
  protected contextLabel(item: WorkQueueItemDto): string {
    const parts = [item.companyName, item.opportunityTitle ?? item.contactName ?? item.leadName]
      .filter((part): part is string => Boolean(part))
      .filter((part, index, all) => all.indexOf(part) === index);

    return parts.join(' · ');
  }

  /** O prazo em palavras. Um "há 12 dias" informa mais que uma data no meio da lista. */
  protected agingLabel(item: WorkQueueItemDto): string {
    if (item.overdueDays !== null && item.overdueDays !== undefined) {
      if (item.overdueDays === 0) return 'Venceu hoje';
      return item.overdueDays === 1 ? 'Atrasado há 1 dia' : `Atrasado há ${item.overdueDays} dias`;
    }

    if (item.ageDays !== null && item.ageDays !== undefined && item.ageDays > 0) {
      return item.ageDays === 1 ? 'Há 1 dia' : `Há ${item.ageDays} dias`;
    }

    return '';
  }

  /**
   * A rota de destino.
   *
   * A API manda a rota pronta e absoluta (`/app/activities/{id}`), e o `routerLink` aceita a
   * string inteira. Quebrá-la em segmentos parecia mais idiomático e produzia link relativo:
   * sem a barra inicial, `['app','activities',id]` resolve contra a rota atual e leva para a
   * raiz.
   */
  protected actionLink(item: WorkQueueItemDto): string {
    return item.actionUrl ?? '/app';
  }
}
