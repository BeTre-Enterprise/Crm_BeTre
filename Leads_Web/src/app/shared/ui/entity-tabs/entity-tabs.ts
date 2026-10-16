import { Component, ElementRef, EventEmitter, Input, Output, inject } from '@angular/core';

export interface EntityTabItem {
  readonly id: string;
  readonly label: string;
}

/**
 * A faixa de secoes de uma tela de detalhe.
 *
 * O detalhe da empresa escreveu a sua propria faixa de abas; contato e oportunidade
 * escreveriam a terceira e a quarta, cada uma com o seu proprio acordo sobre `role`, foco e
 * comportamento de teclado — e a que fosse corrigida primeiro deixaria as outras para tras.
 * A faixa e uma primitiva do Design System: as telas dizem quais secoes existem, e a
 * navegacao entre elas se comporta igual em todas.
 *
 * O teclado e parte do componente, nao um extra: seta move entre abas, Home e End vao para as
 * pontas, e a aba ativa e a unica alcancavel por Tab. Sem isso, uma faixa de sete botoes
 * obriga sete tabuladas para atravessar a tela.
 */
@Component({
  selector: 'app-entity-tabs',
  templateUrl: './entity-tabs.html',
  styleUrl: './entity-tabs.scss',
})
export class EntityTabs {
  private readonly host = inject(ElementRef<HTMLElement>);

  @Input({ required: true }) tabs: readonly EntityTabItem[] = [];
  @Input() active = '';
  @Input() ariaLabel = 'Secoes';
  @Output() readonly activeChange = new EventEmitter<string>();

  protected onKeydown(event: KeyboardEvent, index: number): void {
    const last = this.tabs.length - 1;
    if (last < 0) return;

    let target: number;
    switch (event.key) {
      case 'ArrowRight':
        target = index === last ? 0 : index + 1;
        break;
      case 'ArrowLeft':
        target = index === 0 ? last : index - 1;
        break;
      case 'Home':
        target = 0;
        break;
      case 'End':
        target = last;
        break;
      default:
        return;
    }

    event.preventDefault();
    const tab = this.tabs[target];
    if (!tab) return;

    this.activeChange.emit(tab.id);

    // O foco acompanha a selecao: quem navega por teclado precisa continuar de onde parou,
    // e nao voltar ao inicio da faixa a cada seta.
    const buttons = (this.host.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>(
      '[role="tab"]',
    );
    buttons.item(target)?.focus();
  }
}
