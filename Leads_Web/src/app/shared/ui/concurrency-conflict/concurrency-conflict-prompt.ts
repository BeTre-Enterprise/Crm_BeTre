import { Component, computed, inject } from '@angular/core';

import { ConcurrencyConflictService } from '@core/errors/concurrency-conflict.service';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';

/**
 * Apresenta o conflito de edição concorrente publicado por
 * {@link ConcurrencyConflictService}.
 *
 * Fica montado no shell da aplicação, ao lado do viewport de toasts, porque o conflito
 * pode acontecer em qualquer tela de edição. Reutiliza o `ConfirmDialog` do Design System
 * em vez de introduzir um segundo padrão de modal.
 */
@Component({
  selector: 'app-concurrency-conflict-prompt',
  imports: [ConfirmDialog],
  template: `
    <app-confirm-dialog
      [open]="conflict() !== null"
      title="Registro alterado por outra sessão"
      [message]="message()"
      [confirmText]="confirmText()"
      cancelText="Continuar editando"
      (confirmed)="reconcile()"
      (cancelled)="keepEditing()"
    />
  `,
})
export class ConcurrencyConflictPrompt {
  private readonly conflicts = inject(ConcurrencyConflictService);

  protected readonly conflict = this.conflicts.conflict;

  protected readonly message = computed(() => {
    const conflict = this.conflict();
    if (!conflict) return '';

    const consequence = conflict.canReloadInPlace
      ? 'Recarregar traz a versão atual e descarta as alterações que você ainda não salvou.'
      : 'Recarregar a página traz a versão atual e descarta as alterações que você ainda não salvou.';

    return `${conflict.message} ${consequence}`;
  });

  protected readonly confirmText = computed(() =>
    this.conflict()?.canReloadInPlace ? 'Recarregar dados' : 'Recarregar página',
  );

  protected reconcile(): void {
    this.conflicts.reconcile();
  }

  protected keepEditing(): void {
    this.conflicts.keepEditing();
  }
}
