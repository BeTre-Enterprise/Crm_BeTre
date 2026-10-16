import { Component, Input } from '@angular/core';

import { BRAND_ASSETS } from '@shared/branding/brand-assets';

@Component({
  selector: 'app-empty-state',
  templateUrl: './empty-state.html',
  styleUrl: './state.scss',
})
export class EmptyState {
  protected readonly brandAssets = BRAND_ASSETS;
  @Input() title = 'Nenhum registro encontrado';
  @Input() message = 'Ajuste os filtros ou crie um novo registro quando fizer sentido.';

  /**
   * `compact` para vazios que dividem a tela com outros.
   *
   * O vazio de pagina inteira tem 16rem de altura e uma marca d'agua de ate 13rem — proporcao
   * correta quando ele E a tela. Dentro de uma raia do kanban ou empilhado com outro vazio na
   * mesma pagina, isso vira meia tela de logotipo esmaecido para dizer duas frases: em
   * Comunicacao apareciam dois seguidos, no board ate tres lado a lado.
   *
   * A variante compacta encolhe a caixa e dispensa a marca d'agua — o vazio continua dizendo o
   * que precisa, sem reivindicar a pagina.
   */
  @Input() density: 'page' | 'compact' = 'page';
}
