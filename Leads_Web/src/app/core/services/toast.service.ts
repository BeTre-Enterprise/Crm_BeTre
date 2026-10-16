import { computed, Injectable, signal } from '@angular/core';

import type { Severity } from '@shared/ui/feedback/severity';

/**
 * O toast usa o mesmo vocabulário de severidade do restante do Design System — um tom
 * exclusivo do toast seria um sexto significado que nenhum outro componente conhece.
 */
export type ToastTone = Severity;

export interface ToastMessage {
  id: number;
  tone: ToastTone;
  title: string;
  message: string;
}

const MAX_VISIBLE_TOASTS = 4;
const TOAST_TIMEOUT_MS = 6000;

@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly messagesState = signal<ToastMessage[]>([]);
  private nextId = 1;

  /**
   * Id do toast emitido pelo interceptor de erro no turno atual.
   *
   * O interceptor mostra uma mensagem genérica derivada do status HTTP, e logo em seguida
   * — no mesmo turno síncrono de propagação do erro — a feature costuma mostrar a sua,
   * mais específica. Sem coordenação, o usuário vê duas mensagens sobre a mesma falha.
   * Guardando o id do toast genérico, a mensagem da feature o substitui em vez de empilhar.
   */
  private httpErrorToastId: number | null = null;

  readonly messages = this.messagesState.asReadonly();
  readonly hasMessages = computed(() => this.messagesState().length > 0);

  info(title: string, message: string): void {
    this.show('info', title, message);
  }

  success(title: string, message: string): void {
    this.show('success', title, message);
  }

  warning(title: string, message: string): void {
    this.show('warning', title, message);
  }

  error(title: string, message: string): void {
    this.show('danger', title, message);
  }

  /**
   * Uso exclusivo do interceptor de erro HTTP.
   *
   * A mensagem vale como fallback: se a feature que originou a requisição tiver algo mais
   * específico a dizer sobre a mesma falha, o toast dela toma o lugar deste.
   */
  httpError(tone: ToastTone, title: string, message: string): void {
    const toast = this.show(tone, title, message);
    this.httpErrorToastId = toast.id;

    // A janela de substituição dura apenas o turno atual: o catchError da feature roda de
    // forma síncrona logo após o do interceptor, na mesma propagação do erro.
    queueMicrotask(() => {
      this.httpErrorToastId = null;
    });
  }

  dismiss(id: number): void {
    if (this.httpErrorToastId === id) {
      this.httpErrorToastId = null;
    }

    this.messagesState.update((messages) => messages.filter((message) => message.id !== id));
  }

  clear(): void {
    this.httpErrorToastId = null;
    this.messagesState.set([]);
  }

  private show(tone: ToastTone, title: string, message: string): ToastMessage {
    const replacingHttpErrorId = this.httpErrorToastId;
    this.httpErrorToastId = null;

    const toast: ToastMessage = {
      id: this.nextId++,
      tone,
      title,
      message,
    };

    this.messagesState.update((messages) => {
      const withoutReplaced =
        replacingHttpErrorId === null
          ? messages
          : messages.filter((item) => item.id !== replacingHttpErrorId);

      return [...withoutReplaced, toast].slice(-MAX_VISIBLE_TOASTS);
    });

    window.setTimeout(() => this.dismiss(toast.id), TOAST_TIMEOUT_MS);

    return toast;
  }
}
