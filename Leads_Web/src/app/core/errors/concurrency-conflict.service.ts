import { DestroyRef, inject, Injectable, signal } from '@angular/core';

import type { NormalizedApiError } from './api-error.model';

export interface ConcurrencyConflict {
  message: string;
  requestId: string | null;
  /** `true` quando a tela atual sabe recarregar apenas os próprios dados. */
  canReloadInPlace: boolean;
}

/**
 * Conflito de edição concorrente (HTTP 409 `concurrency_conflict`).
 *
 * A API rejeita a escrita quando o `rowVersion` enviado não é mais o atual — ou seja,
 * outra pessoa salvou o mesmo registro nesse intervalo. Um toast informativo não basta:
 * o usuário precisa **escolher** entre descartar o que digitou e recarregar o estado atual,
 * ou continuar editando ciente da divergência. O que não pode acontecer é a tela seguir
 * como se nada tivesse mudado e a próxima tentativa sobrescrever o trabalho do outro.
 *
 * Telas de detalhe registram como recarregar apenas os próprios dados; sem registro, o
 * fallback é recarregar a página inteira — mais bruto, porém honesto e nunca silencioso.
 */
@Injectable({ providedIn: 'root' })
export class ConcurrencyConflictService {
  private readonly conflictState = signal<ConcurrencyConflict | null>(null);
  private reloader: (() => void) | null = null;

  readonly conflict = this.conflictState.asReadonly();

  /**
   * Registra como a tela atual recarrega os próprios dados.
   *
   * A limpeza é automática quando o componente é destruído, então uma tela nunca herda o
   * recarregador da anterior.
   */
  registerReloader(reload: () => void, destroyRef: DestroyRef = inject(DestroyRef)): void {
    this.reloader = reload;
    destroyRef.onDestroy(() => {
      if (this.reloader === reload) {
        this.reloader = null;
      }
    });
  }

  report(error: NormalizedApiError): void {
    this.conflictState.set({
      message: error.message,
      requestId: error.requestId,
      canReloadInPlace: this.reloader !== null,
    });
  }

  /** Descarta o estado local divergente e recarrega o registro. */
  reconcile(): void {
    const reload = this.reloader;
    this.conflictState.set(null);

    if (reload) {
      reload();
      return;
    }

    window.location.reload();
  }

  /** Mantém o que o usuário digitou; a divergência continua conhecida por ele. */
  keepEditing(): void {
    this.conflictState.set(null);
  }
}
