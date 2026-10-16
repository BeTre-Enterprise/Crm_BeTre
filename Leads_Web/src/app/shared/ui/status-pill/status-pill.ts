import { Component, computed, input } from '@angular/core';

import { SEVERITY_GLYPH, SEVERITY_LABEL, type Severity } from '@shared/ui/feedback/severity';

/**
 * `muted` e `brand` não são severidades: o primeiro é ausência de destaque e o segundo é
 * ênfase de marca. Ficam aqui como tons de apresentação, sobre o mesmo vocabulário.
 */
export type StatusPillTone = Severity | 'muted' | 'brand';

/**
 * Rótulo compacto de estado.
 *
 * Além da cor, exibe o glifo da severidade — cor não pode ser o único sinal — e anuncia a
 * severidade por texto para leitores de tela.
 */
@Component({
  selector: 'app-status-pill',
  templateUrl: './status-pill.html',
  styleUrl: './status-pill.scss',
})
export class StatusPill {
  readonly label = input.required<string>();
  readonly tone = input<StatusPillTone>('muted');

  protected readonly normalizedTone = computed(() =>
    this.tone() === 'neutral' ? 'muted' : this.tone(),
  );

  /** `muted` e `brand` não comunicam severidade, então não ganham glifo. */
  protected readonly severity = computed<Severity | null>(() => {
    const tone = this.tone();
    return tone === 'muted' || tone === 'brand' || tone === 'neutral' ? null : tone;
  });

  protected readonly glyph = computed(() => {
    const severity = this.severity();
    return severity ? SEVERITY_GLYPH[severity] : null;
  });

  protected readonly severityLabel = computed(() => {
    const severity = this.severity();
    return severity ? SEVERITY_LABEL[severity] : null;
  });
}
