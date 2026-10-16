import { Component, inject } from '@angular/core';

import { ToastService, type ToastTone } from '@core/services/toast.service';
import { SEVERITY_GLYPH, SEVERITY_LABEL, type Severity } from '@shared/ui/feedback/severity';

/**
 * Fila de confirmações passageiras.
 *
 * Toast serve para o que **já aconteceu** e não exige ação. Erro de campo pertence ao
 * campo; decisão pendente pertence a um diálogo; contexto que o usuário precisa enquanto
 * decide pertence a uma mensagem em linha.
 */
@Component({
  selector: 'app-toast-viewport',
  templateUrl: './toast-viewport.html',
  styleUrl: './toast-viewport.scss',
})
export class ToastViewport {
  protected readonly toasts = inject(ToastService);

  /** O tom do toast já é o vocabulário de severidade; `info` cobre o caso neutro. */
  protected severity(tone: ToastTone): Severity {
    return tone;
  }

  protected glyph(tone: ToastTone): string {
    return SEVERITY_GLYPH[this.severity(tone)];
  }

  protected severityLabel(tone: ToastTone): string {
    return SEVERITY_LABEL[this.severity(tone)];
  }
}
