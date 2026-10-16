import { Component, EventEmitter, Input, Output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { EmptyState } from '@shared/ui/states/empty-state';
import { StatusPill } from '@shared/ui/status-pill/status-pill';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import {
  dedupeConfidenceLabel,
  dedupeConfidenceTone,
  dedupeEntityLabel,
  dedupeEntityRoute,
  dedupeSignalLabels,
  dedupeTitle,
  type DedupeEntityType,
  type DedupeRecord,
} from '../../models/dedupe.models';

/**
 * Os candidatos a duplicado de um registro que já existe.
 *
 * Mostra confiança e sinais em vez de um número: "87%" não diz o que fazer, e o usuário
 * precisa decidir entre unificar e ignorar. "Mesmo CNPJ" decide sozinho; "mesmo nome" pede
 * que alguém olhe.
 */
@Component({
  selector: 'app-duplicate-candidates-list',
  imports: [DateTimePipe, EmptyState, RouterLink, StatusPill],
  templateUrl: './duplicate-candidates-list.html',
  styleUrl: './duplicate-candidates-list.scss',
})
export class DuplicateCandidatesList {
  @Input({ required: true }) entityType!: DedupeEntityType;
  @Input() candidates: readonly DedupeRecord[] = [];
  @Input() canMerge = false;
  @Input() loading = false;

  @Output() readonly mergeRequested = new EventEmitter<DedupeRecord>();

  protected title(candidate: DedupeRecord): string {
    return dedupeTitle(candidate);
  }

  protected signals(candidate: DedupeRecord): readonly string[] {
    return dedupeSignalLabels(candidate);
  }

  protected confidence(candidate: DedupeRecord): string {
    return dedupeConfidenceLabel(candidate.confidence);
  }

  protected tone(candidate: DedupeRecord): 'danger' | 'warning' | 'neutral' {
    return dedupeConfidenceTone(candidate.confidence);
  }

  protected routeOf(candidate: DedupeRecord): readonly string[] {
    return dedupeEntityRoute(candidate.entityType as DedupeEntityType, candidate.id);
  }

  protected entityLabel(): string {
    return dedupeEntityLabel(this.entityType);
  }
}
