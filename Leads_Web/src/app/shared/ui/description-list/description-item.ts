import { Component, Input } from '@angular/core';

/**
 * Um par rótulo/valor. O valor é projetado, para comportar texto, selo ou componente inteiro.
 *
 * `display: contents` no host faz o `<div>` interno virar filho direto do grid da lista — sem
 * isso o elemento do componente seria a célula e o `<div>` ficaria dentro dela, quebrando o
 * alinhamento entre pares. Os estilos vivem aqui, e não na lista, porque a encapsulação de
 * estilo do Angular não alcança o conteúdo de outro componente.
 */
@Component({
  selector: 'app-description-item',
  template: `
    <div class="description-item">
      <dt class="description-item__label">{{ label }}</dt>
      <dd class="description-item__value"><ng-content /></dd>
    </div>
  `,
  styles: `
    :host {
      display: contents;
    }

    .description-item {
      display: grid;
      gap: var(--space-1);
      min-width: 0;
      padding: var(--space-3) var(--space-4);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-md);
      background: var(--color-surface-elev);
    }

    .description-item__label {
      color: var(--color-text-muted);
      font-size: var(--font-size-xs);
      font-weight: 600;
      letter-spacing: 0.04em;
      text-transform: uppercase;
    }

    .description-item__value {
      margin: 0;
      min-width: 0;
      color: var(--color-text-strong);
      font-weight: 600;
      overflow-wrap: break-word;
    }
  `,
})
export class DescriptionItem {
  @Input({ required: true }) label = '';
}
