import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import type { DuplicateCandidatesResponse } from '@core/api/generated';

import {
  dedupeBlocks,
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
 * O aviso de duplicidade dentro do formulário, antes de salvar.
 *
 * Match forte e match provável precisam ser visualmente diferentes porque exigem decisões
 * diferentes: com o mesmo CNPJ não há o que decidir — o registro já existe e o caminho é
 * abri-lo; com o mesmo telefone há, e é a pessoa quem sabe.
 *
 * Tratar os dois igual devolve ao usuário o trabalho de classificação que o backend já fez,
 * e o resultado prático é que ele ignora os dois.
 */
@Component({
  selector: 'app-duplicate-alert',
  imports: [RouterLink],
  templateUrl: './duplicate-alert.html',
  styleUrl: './duplicate-alert.scss',
})
export class DuplicateAlert {
  readonly entityType = input.required<DedupeEntityType>();
  readonly result = input<DuplicateCandidatesResponse | null>(null);
  readonly checking = input(false);

  /** Quando o usuário decide seguir mesmo assim, com um candidato em mente. */
  readonly acknowledged = output<DedupeRecord>();

  protected readonly candidates = computed(() => this.result()?.candidates ?? []);
  protected readonly blocked = computed(() => dedupeBlocks(this.result()?.recommendedAction));
  protected readonly visible = computed(() => this.candidates().length > 0);

  protected readonly headline = computed(() =>
    this.blocked()
      ? `Este ${this.entityLabel()} já existe`
      : `Pode ser um ${this.entityLabel()} que já existe`,
  );

  protected readonly explanation = computed(() =>
    this.blocked()
      ? 'A identidade coincide com um registro existente. Abra o registro em vez de criar outro.'
      : 'Encontramos coincidências. Confira antes de salvar; se for outro registro mesmo, siga em frente.',
  );

  protected title(candidate: DedupeRecord): string {
    return dedupeTitle(candidate);
  }

  protected signals(candidate: DedupeRecord): readonly string[] {
    return dedupeSignalLabels(candidate);
  }

  protected confidence(candidate: DedupeRecord): string {
    return dedupeConfidenceLabel(candidate.confidence);
  }

  protected toneOf(candidate: DedupeRecord): string {
    return dedupeConfidenceTone(candidate.confidence);
  }

  protected routeOf(candidate: DedupeRecord): readonly string[] {
    return dedupeEntityRoute(candidate.entityType as DedupeEntityType, candidate.id);
  }

  protected entityLabel(): string {
    return dedupeEntityLabel(this.entityType());
  }
}
