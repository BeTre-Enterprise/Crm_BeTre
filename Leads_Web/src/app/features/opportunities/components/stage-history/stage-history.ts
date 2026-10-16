import { Component, Input } from '@angular/core';

import type { OpportunityStageStep } from '@core/api/generated';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { EmptyState } from '@shared/ui/states/empty-state';

/** Uma etapa do caminho, já com quem a moveu resolvido pela tela. */
export interface StageHistoryEntry extends OpportunityStageStep {
  readonly actorLabel: string;
}

/**
 * O caminho do negócio, com o tempo que ele passou em cada etapa.
 *
 * A lista dizia só de onde para onde e quando — e "de onde para onde" não responde a
 * pergunta que se faz olhando um negócio parado: onde ele travou. O tempo em etapa é o
 * dado que mostra isso, e ele já vem calculado no overview.
 */
@Component({
  selector: 'app-stage-history',
  imports: [DateTimePipe, EmptyState],
  templateUrl: './stage-history.html',
  styleUrl: './stage-history.scss',
})
export class StageHistory {
  @Input() items: readonly StageHistoryEntry[] = [];

  protected sorted(): readonly StageHistoryEntry[] {
    return [...this.items].sort(
      (a, b) => Date.parse(b.changedAt ?? '') - Date.parse(a.changedAt ?? ''),
    );
  }

  protected dwellLabel(days: number | null | undefined): string {
    const value = Number(days ?? 0);
    if (!Number.isFinite(value) || value <= 0) return 'Menos de um dia nesta etapa';
    if (value === 1) return '1 dia nesta etapa';
    return `${value} dias nesta etapa`;
  }
}
