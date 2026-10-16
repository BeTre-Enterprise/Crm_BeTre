import { Component, input } from '@angular/core';

/**
 * Espaço reservado enquanto o conteúdo carrega.
 *
 * Serve quando a **forma** do que vem é previsível — uma lista, um cartão de detalhe.
 * Nesses casos o esqueleto evita o salto de layout e comunica progresso melhor que um
 * spinner. Quando a forma não é previsível, use `LoadingState`.
 *
 * O bloco é decorativo: quem usa leitor de tela recebe o anúncio pela região com
 * `aria-busy`, não por uma sequência de retângulos.
 */
@Component({
  selector: 'app-skeleton',
  template: `<span class="skeleton" [style.width]="width()" [style.height]="height()" aria-hidden="true"></span>`,
  styleUrl: './skeleton.scss',
})
export class Skeleton {
  readonly width = input('100%');
  readonly height = input('1rem');
}
