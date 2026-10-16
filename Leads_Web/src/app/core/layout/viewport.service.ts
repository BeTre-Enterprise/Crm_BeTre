import { DestroyRef, Injectable, inject, signal } from '@angular/core';

/**
 * A largura em que o board deixa de caber lado a lado.
 *
 * Casado com o breakpoint que o CSS do pipeline já usava: um valor só, para a tela e o
 * componente nunca discordarem sobre qual layout está no ar.
 */
export const COMPACT_VIEWPORT_QUERY = '(max-width: 760px)';

/**
 * Diz se a tela está estreita, como sinal.
 *
 * A alternativa seria decidir por CSS e renderizar as duas versões, escondendo uma. Num
 * board isso significa montar duas listas de cartões e manter as duas em memória — e, pior,
 * duplicar os alvos de teclado e de leitor de tela, que continuam alcançando o que está
 * escondido.
 */
@Injectable({ providedIn: 'root' })
export class ViewportService {
  private readonly destroyRef = inject(DestroyRef);
  private readonly compactSignal = signal(false);

  /** Verdadeiro quando a tela é estreita o bastante para uma coluna só. */
  readonly isCompact = this.compactSignal.asReadonly();

  constructor() {
    const query = this.createMediaQuery();
    if (!query) return;

    this.compactSignal.set(query.matches);

    const listener = (event: MediaQueryListEvent) => this.compactSignal.set(event.matches);
    query.addEventListener('change', listener);
    this.destroyRef.onDestroy(() => query.removeEventListener('change', listener));
  }

  private createMediaQuery(): MediaQueryList | null {
    return typeof window !== 'undefined' && typeof window.matchMedia === 'function'
      ? window.matchMedia(COMPACT_VIEWPORT_QUERY)
      : null;
  }
}
