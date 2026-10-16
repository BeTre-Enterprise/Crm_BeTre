import { Component, EventEmitter, Input, Output, input, signal, computed } from '@angular/core';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';
import type { SelectOption } from '../forms/select-option';
import { Listbox } from '../forms/listbox/listbox';
import { FormField } from '../forms/form-field/form-field';

type ConfirmTone = 'default' | 'danger';

/** Uma opção de motivo estruturado. O `id` vai para a API; o `label` é o que a pessoa lê. */
export interface ConfirmReasonOption {
  readonly id: string;
  readonly label: string;
}

/** O que a confirmação devolve quando o motivo é estruturado. */
export interface ConfirmDecision {
  readonly reasonId: string;
  readonly detail: string;
}

/**
 * Confirmação de uma ação que o usuário não deveria disparar sem pensar.
 *
 * Quando usar diálogo em vez dos outros canais de feedback: quando a decisão precisa
 * acontecer **antes** de qualquer outra coisa. Aviso que o usuário pode ler no seu tempo
 * é mensagem em linha; confirmação de algo já concluído é toast.
 *
 * Para ação destrutiva, `impact` explica o que acontece — "Tem certeza?" não informa nada
 * — e `requireReason` exige o motivo quando a regra de negócio precisa registrá-lo.
 *
 * Foco, armadilha de foco, `Escape` e devolução de foco vêm de `OverlayHost`; aqui só se
 * decide **onde** o foco entra: no botão de cancelar, para que um `Enter` reflexivo não
 * confirme uma ação destrutiva.
 */
@Component({
  imports: [FormField, Listbox, OverlayHost],
  selector: 'app-confirm-dialog',
  templateUrl: './confirm-dialog.html',
  styleUrl: './confirm-dialog.scss',
})
export class ConfirmDialog {
  @Input() open = false;
  @Input() title = 'Confirmar acao';
  @Input() message = 'Tem certeza que deseja continuar?';
  @Input() confirmText = 'Confirmar';
  @Input() cancelText = 'Cancelar';
  @Input() tone: ConfirmTone = 'default';

  /** Consequências concretas da ação. Cada item é uma frase curta e verificável. */
  readonly impact = input<readonly string[] | null>(null);
  readonly requireReason = input(false);
  readonly reasonLabel = input('Motivo');
  readonly reasonHint = input<string | null>(null);

  /**
   * Catálogo de motivos, quando a decisão precisa de um motivo **classificado** e não de
   * texto livre.
   *
   * Motivo digitado à mão não chega a relatório: "sem verba", "Sem Verba" e "cliente sem
   * budget" viram três respostas diferentes para a mesma coisa. Com o catálogo, o texto
   * livre continua existindo como detalhe — ele é onde mora o que o catálogo não previu.
   */
  readonly reasonOptions = input<readonly ConfirmReasonOption[] | null>(null);
  readonly reasonOptionsLabel = input('Motivo');
  readonly detailLabel = input('Detalhe (opcional)');

  @Output() readonly confirmed = new EventEmitter<string>();

  /** Emitido junto com `confirmed` quando há catálogo: id classificado e detalhe livre. */
  @Output() readonly decided = new EventEmitter<ConfirmDecision>();
  @Output() readonly cancelled = new EventEmitter<void>();

  protected readonly reason = signal('');
  protected readonly reasonId = signal('');
  protected readonly reasonTouched = signal(false);

  protected readonly reasonListboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: 'Selecione' },
    ...(this.reasonOptions() ?? []).map((option) => ({ value: option.id, label: option.label })),
  ]);

  protected get hasReasonCatalog(): boolean {
    return (this.reasonOptions()?.length ?? 0) > 0;
  }

  protected get reasonIdMissing(): boolean {
    return this.hasReasonCatalog && this.reasonId().length === 0;
  }

  protected get reasonMissing(): boolean {
    return this.requireReason() && this.reason().trim().length === 0;
  }

  protected confirm(): void {
    if (this.reasonMissing || this.reasonIdMissing) {
      this.reasonTouched.set(true);
      return;
    }

    const detail = this.reason().trim();
    if (this.hasReasonCatalog) this.decided.emit({ reasonId: this.reasonId(), detail });
    this.confirmed.emit(detail);
    this.reset();
  }

  protected cancel(): void {
    this.cancelled.emit();
    this.reset();
  }

  private reset(): void {
    this.reason.set('');
    this.reasonId.set('');
    this.reasonTouched.set(false);
  }
}
