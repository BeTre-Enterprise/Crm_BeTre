import { Component, computed, EventEmitter, Input, Output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

/**
 * Uma decisão que exige motivo, com o impacto à vista.
 *
 * Substitui o `return-proposal-dialog`, que reabria a própria versão enviada — operação que a
 * Issue Leads_API#60 removeu da API e que continuou na tela, falhando só no clique.
 *
 * Serve às quatro decisões que pedem justificativa: abrir a versão seguinte, cancelar, remover
 * das listas e apagar da tabela. São diálogos diferentes na cabeça de quem opera, mas a mesma
 * pergunta na tela — "por quê?" — e um componente por verbo faria quatro cópias do mesmo campo
 * de texto divergirem com o tempo.
 */
@Component({
  selector: 'app-proposal-reason-dialog',
  imports: [FormsModule, OverlayHost, TextareaField],
  templateUrl: './proposal-reason-dialog.html',
  styleUrl: '../proposal-dialog.scss',
})
export class ProposalReasonDialog {
  @Input() open = false;
  @Input({ required: true }) eyebrow = '';
  @Input({ required: true }) title = '';
  @Input() description = '';

  /** O que acontece depois de confirmar. Uma linha por consequência, sem eufemismo. */
  @Input() impact: readonly string[] = [];
  @Input() label = 'Motivo obrigatório';
  @Input() confirmText = 'Confirmar';
  @Input() tone: 'primary' | 'danger' = 'primary';
  @Input() pending = false;

  /** Impedimentos devolvidos pela API quando a ação foi recusada. */
  @Input() blockers: readonly string[] = [];
  @Input() blockersHint = '';

  @Output() cancelled = new EventEmitter<void>();
  @Output() confirmed = new EventEmitter<string>();

  protected readonly reason = signal('');
  protected readonly touched = signal(false);

  /** O erro só aparece depois da primeira tentativa: cobrar antes é ruído. */
  protected readonly missingReason = computed(() => this.touched() && !this.reason().trim());

  protected confirm(): void {
    this.touched.set(true);
    const reason = this.reason().trim();
    if (reason) this.confirmed.emit(reason);
  }

  protected close(): void {
    this.reason.set('');
    this.touched.set(false);
    this.cancelled.emit();
  }
}
