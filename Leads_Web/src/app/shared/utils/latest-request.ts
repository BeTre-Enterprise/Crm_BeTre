import type { DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subject, switchMap } from 'rxjs';

/**
 * Uma requisição por vez: começar outra cancela a anterior.
 *
 * As telas de lista recarregavam assinando uma busca nova a cada mudança de filtro, página ou
 * ordenação, sem encerrar a anterior. Duas chamadas em voo não têm ordem garantida de
 * resposta: trocar o filtro e trocar de novo antes da primeira voltar podia deixar a tela
 * mostrando o resultado do filtro antigo — com os campos preenchidos com o novo. O erro não
 * aparece em teste manual tranquilo; aparece em quem digita rápido e em conexão ruim.
 *
 * `switchMap` é o que resolve: a assinatura anterior é encerrada quando a próxima começa, e a
 * resposta abandonada nunca chega ao sinal.
 */
export class LatestRequest<T> {
  private readonly runs = new Subject<() => Observable<T>>();

  constructor(destroyRef: DestroyRef, handle: (value: T) => void) {
    this.runs
      .pipe(
        switchMap((start) => start()),
        takeUntilDestroyed(destroyRef),
      )
      .subscribe(handle);
  }

  /** Dispara `start`, cancelando o que ainda estiver em voo. */
  run(start: () => Observable<T>): void {
    this.runs.next(start);
  }
}
