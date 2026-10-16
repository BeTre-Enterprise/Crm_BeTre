import { Component, EventEmitter, Output, computed, input, signal } from '@angular/core';

/**
 * Barra de filtros de uma listagem.
 *
 * O conteúdo padrão são os filtros **primários** — os que a maior parte das buscas usa.
 * Filtros secundários vão no slot `[advanced]`, atrás de uma divulgação: um bloco alto de
 * filtros empurra a listagem para fora da tela, e é a listagem que a pessoa veio ver.
 *
 * `activeAdvancedCount` mantém visível que existe filtro escondido — filtro esquecido
 * dentro de uma seção fechada faz o usuário achar que a busca está quebrada.
 */
@Component({
  selector: 'app-filter-bar',
  templateUrl: './filter-bar.html',
  styleUrl: './filter-bar.scss',
})
export class FilterBar {
  readonly hasAdvanced = input(false);
  readonly advancedLabel = input('Filtros avançados');
  readonly activeAdvancedCount = input(0);

  @Output() readonly submitted = new EventEmitter<void>();
  @Output() readonly cleared = new EventEmitter<void>();

  private readonly manuallyExpanded = signal(false);

  /** Com filtro avançado ativo, esconder a seção esconderia o motivo do resultado. */
  protected readonly advancedExpanded = computed(
    () => this.manuallyExpanded() || this.activeAdvancedCount() > 0,
  );

  protected toggleAdvanced(): void {
    this.manuallyExpanded.update((expanded) => !expanded);
  }

  protected submit(): void {
    this.submitted.emit();
  }

  protected clear(): void {
    this.manuallyExpanded.set(false);
    this.cleared.emit();
  }
}
