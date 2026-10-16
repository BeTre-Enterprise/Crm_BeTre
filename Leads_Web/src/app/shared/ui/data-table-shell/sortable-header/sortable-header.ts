import { Component, computed, input, output } from '@angular/core';

import type { DataTableSort, SortDirection } from '../data-table-shell';

/**
 * Cabeçalho de coluna ordenável.
 *
 * Aplica-se ao próprio `<th>` para que `aria-sort` fique onde o leitor de tela procura —
 * na célula de cabeçalho, e não em um elemento interno. O conteúdo projetado é o rótulo
 * da coluna.
 *
 * A direção é indicada por seta, não apenas pela cor ou pela posição, e a alternância
 * asc/desc vive aqui — antes cada tabela repetia `sortDir === 'asc' ? 'desc' : 'asc'` no
 * template, o que só funciona enquanto a coluna clicada é a que já estava ordenada.
 */
@Component({
  selector: 'th[app-sortable-header]',
  templateUrl: './sortable-header.html',
  styleUrl: './sortable-header.scss',
  host: {
    '[attr.aria-sort]': 'ariaSort()',
    scope: 'col',
  },
})
export class SortableHeader {
  /** Nome do campo enviado no `sortBy`. */
  readonly column = input.required<string>();
  readonly sortBy = input<string>('');
  readonly sortDir = input<SortDirection>('asc');

  readonly sortChange = output<DataTableSort>();

  protected readonly active = computed(() => this.sortBy() === this.column());

  protected readonly ariaSort = computed(() =>
    this.active() ? (this.sortDir() === 'asc' ? 'ascending' : 'descending') : 'none',
  );

  protected readonly indicator = computed(() => {
    if (!this.active()) return '↕';
    return this.sortDir() === 'asc' ? '↑' : '↓';
  });

  /** O que o botão anuncia: o que vai acontecer, não o estado atual. */
  protected readonly actionLabel = computed(() =>
    this.active() && this.sortDir() === 'asc' ? 'Ordenar decrescente' : 'Ordenar crescente',
  );

  protected toggle(): void {
    const sortDir: SortDirection = this.active() && this.sortDir() === 'asc' ? 'desc' : 'asc';
    this.sortChange.emit({ sortBy: this.column(), sortDir });
  }
}
