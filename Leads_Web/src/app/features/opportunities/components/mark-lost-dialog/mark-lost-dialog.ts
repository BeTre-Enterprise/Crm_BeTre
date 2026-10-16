import { Component, EventEmitter, Input, Output, computed, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

import type { ReferenceCatalogItem } from '@features/admin-reference-catalogs/models/reference-catalog.models';

/** O que a tela precisa saber para registrar a perda. */
export interface MarkLostDecision {
  readonly lossReasonId: string;
  readonly reason: string;
}

/**
 * Fechamento de oportunidade perdida.
 *
 * O motivo agora e escolhido do catalogo, e nao digitado. Motivo digitado a mao nao chega
 * a relatorio: "sem verba", "Sem Verba" e "cliente sem budget" viram tres respostas
 * diferentes para a mesma coisa, e a pergunta que o funil fechado existe para responder —
 * por que perdemos — deixa de ter resposta agregavel.
 *
 * O texto livre continua, como detalhe opcional: ele e onde mora o que o catalogo nao
 * previu, e e a materia-prima do proximo motivo cadastrado.
 */
@Component({
  selector: 'app-mark-lost-dialog',
  imports: [FormsModule, OverlayHost, SelectField, TextareaField],
  templateUrl: './mark-lost-dialog.html',
  styleUrl: '../opportunity-dialog.scss',
})
export class MarkLostDialog {
  @Input() open = false;
  readonly reasons = input<readonly ReferenceCatalogItem[]>([]);
  @Output() cancelled = new EventEmitter<void>();
  @Output() confirmed = new EventEmitter<MarkLostDecision>();

  protected readonly reason = signal('');
  protected readonly lossReasonId = signal('');
  protected readonly touched = signal(false);

  /** O catalogo vira vocabulario do SelectField; a traducao mora aqui, nao no template. */
  protected readonly reasonOptions = computed<readonly SelectOption[]>(() =>
    this.reasons().map((item) => ({ value: item.id, label: item.name })),
  );

  protected readonly lossReasonError = computed(() =>
    this.touched() && !this.lossReasonId() ? 'Escolha o motivo da perda.' : null,
  );

  protected confirm(): void {
    this.touched.set(true);
    const lossReasonId = this.lossReasonId();
    if (!lossReasonId) return;

    this.confirmed.emit({ lossReasonId, reason: this.reason().trim() });
  }
}
