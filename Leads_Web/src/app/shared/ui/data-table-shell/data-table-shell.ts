import { Component, EventEmitter, Input, Output } from '@angular/core';

import { Skeleton } from '@shared/ui/feedback/skeleton/skeleton';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';

export type SortDirection = 'asc' | 'desc';

export interface DataTableSort {
  sortBy: string;
  sortDir: SortDirection;
}

@Component({
  selector: 'app-data-table-shell',
  imports: [EmptyState, ErrorState, Skeleton],
  templateUrl: './data-table-shell.html',
  styleUrl: './data-table-shell.scss',
})
export class DataTableShell {
  @Input() loading = false;
  @Input() empty = false;
  @Input() errorMessage = '';

  /**
   * Quando há filtro aplicado, "nenhum registro" e "nenhum resultado" são situações
   * diferentes: a primeira pede criar o primeiro registro; a segunda pede afrouxar o
   * filtro. Tratar as duas com o mesmo texto manda o usuário criar um registro que
   * provavelmente já existe.
   */
  @Input() filtered = false;

  @Input() emptyTitle = 'Nenhum registro encontrado';
  @Input() emptyMessage = 'Crie o primeiro registro quando fizer sentido.';
  @Input() noResultsTitle = 'Nenhum resultado para estes filtros';
  @Input() noResultsMessage = 'Remova ou afrouxe um filtro para ver mais registros.';

  @Input() totalItems: number | null = null;
  @Input() page = 1;
  @Input() pageSize = 20;
  @Input() sortBy = '';
  @Input() sortDir: SortDirection = 'asc';

  /** Linhas do esqueleto enquanto carrega; a forma de uma listagem é previsível. */
  @Input() skeletonRows = 6;

  @Output() readonly pageChange = new EventEmitter<number>();
  @Output() readonly sortChange = new EventEmitter<DataTableSort>();

  protected get skeletonLines(): readonly number[] {
    return Array.from({ length: Math.max(1, this.skeletonRows) }, (_, index) => index);
  }

  protected get showingFrom(): number {
    if (!this.totalItems || this.totalItems <= 0) {
      return 0;
    }

    return (this.page - 1) * this.pageSize + 1;
  }

  protected get showingTo(): number {
    if (!this.totalItems || this.totalItems <= 0) {
      return 0;
    }

    return Math.min(this.page * this.pageSize, this.totalItems);
  }

  protected get totalPages(): number {
    if (!this.totalItems || this.pageSize <= 0) return 1;
    return Math.max(1, Math.ceil(this.totalItems / this.pageSize));
  }

  protected get canGoPrevious(): boolean {
    return this.page > 1;
  }

  protected get canGoNext(): boolean {
    return this.totalItems !== null && this.page * this.pageSize < this.totalItems;
  }

  protected previousPage(): void {
    if (this.canGoPrevious) {
      this.pageChange.emit(this.page - 1);
    }
  }

  protected nextPage(): void {
    if (this.canGoNext) {
      this.pageChange.emit(this.page + 1);
    }
  }

  requestSort(sortBy: string): void {
    const sortDir = this.sortBy === sortBy && this.sortDir === 'asc' ? 'desc' : 'asc';
    this.sortChange.emit({ sortBy, sortDir });
  }
}
