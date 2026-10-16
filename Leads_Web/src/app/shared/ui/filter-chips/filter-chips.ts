import { Component, ElementRef, EventEmitter, Input, Output, inject } from '@angular/core';

export interface FilterChipItem {
  readonly id: string;
  readonly label: string;
  /** Explicação curta do recorte, quando o rótulo sozinho não distingue ("Novos" x "Para qualificar"). */
  readonly hint?: string;
  /** Contagem do recorte, quando o número ajuda a escolher antes de clicar. */
  readonly count?: number | null;
}

/**
 * A faixa de recortes de uma listagem.
 *
 * "Fila completa / Novos / Para qualificar", "Todas / Abertas / Ganhas / Perdidas",
 * "Hoje / Próximas / Atrasadas" — a mesma faixa, escrita à mão em cada tela, cada uma com o seu
 * acordo sobre o que significa estar ativo.
 *
 * NÃO é `app-entity-tabs`. Aquele componente é `role="tablist"`, para as seções de uma tela de
 * detalhe: existe um painel por aba, e a aba diz qual painel está visível. Aqui não há painel
 * nenhum — há uma lista que muda de conteúdo. Marcar isto como aba anunciaria a leitores de tela
 * uma estrutura que a página não tem.
 *
 * O que estas faixas são, de fato, é uma escolha entre opções mutuamente exclusivas: um
 * radiogroup. É essa a semântica aqui, e é ela que corrige o que as versões manuais erravam —
 * Leads usava `aria-current`, que descreve localização de navegação e não seleção de filtro, e
 * Oportunidades não expunha estado nenhum: quem usa leitor de tela não tinha como saber qual
 * recorte estava aplicado, porque a única pista era uma classe de CSS.
 *
 * O teclado acompanha a semântica, como manda o padrão de radiogroup: seta move E seleciona,
 * Home e End vão para as pontas, e só a opção ativa é alcançável por Tab — atravessar seis
 * recortes não deve custar seis tabuladas.
 */
@Component({
  selector: 'app-filter-chips',
  templateUrl: './filter-chips.html',
  styleUrl: './filter-chips.scss',
})
export class FilterChips {
  private readonly host = inject(ElementRef<HTMLElement>);

  @Input({ required: true }) chips: readonly FilterChipItem[] = [];
  @Input() active = '';
  @Input({ required: true }) ariaLabel = '';
  @Output() readonly activeChange = new EventEmitter<string>();

  protected onKeydown(event: KeyboardEvent, index: number): void {
    const last = this.chips.length - 1;
    if (last < 0) return;

    let target: number;
    switch (event.key) {
      case 'ArrowRight':
      case 'ArrowDown':
        target = index === last ? 0 : index + 1;
        break;
      case 'ArrowLeft':
      case 'ArrowUp':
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
    const chip = this.chips[target];
    if (!chip) return;

    // Num radiogroup a seta seleciona, não só move o foco — é o comportamento que o padrão
    // define e o que evita o estado "focado mas não escolhido", que ninguém consegue explicar.
    this.activeChange.emit(chip.id);
    const chips = (this.host.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>(
      '[role="radio"]',
    );
    chips.item(target)?.focus();
  }
}
