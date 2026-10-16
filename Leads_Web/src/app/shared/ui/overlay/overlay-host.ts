import {
  Directive,
  ElementRef,
  effect,
  inject,
  input,
  output,
  untracked,
  type OnDestroy,
} from '@angular/core';

/**
 * `tabindex="-1"` é excluído em todas as entradas: um elemento assim é focável por
 * código, mas não por `Tab` — incluí-lo na armadilha faria o foco parar em algo que o
 * usuário de teclado nunca alcançaria sozinho, como o botão de fundo de um diálogo.
 */
const FOCUSABLE_SELECTOR = [
  'a[href]:not([tabindex="-1"])',
  'button:not([disabled]):not([tabindex="-1"])',
  'input:not([disabled]):not([type="hidden"]):not([tabindex="-1"])',
  'select:not([disabled]):not([tabindex="-1"])',
  'textarea:not([disabled]):not([tabindex="-1"])',
  '[tabindex]:not([tabindex="-1"])',
].join(', ');

/**
 * Comportamento comum a qualquer sobreposição modal: modal, drawer ou assistente.
 *
 * Aplicada ao elemento raiz da sobreposição, que normalmente é criado e destruído por um
 * `@if (open)` — então abrir e fechar coincidem com o ciclo de vida da diretiva. Uma
 * sobreposição que permanece no DOM, como o drawer de navegação, informa o estado por
 * `[appOverlayHostActive]`.
 *
 * Resolve três coisas que cada diálogo do CRM resolvia de um jeito, ou não resolvia:
 *
 * - **Foco entra.** Abrir uma sobreposição sem mover o foco deixa quem usa teclado ou
 *   leitor de tela lendo a página que acabou de ficar inacessível.
 * - **Foco não escapa.** Sem armadilha de foco, `Tab` sai da sobreposição e vai para os
 *   controles atrás dela, que estão inertes na prática mas não para o teclado.
 * - **Foco volta.** Ao fechar, o foco retorna ao elemento que abriu a sobreposição. Sem
 *   isso ele vai para o início do documento e a pessoa perde o lugar.
 *
 * `Escape` emite `dismissed`; quem hospeda decide se fecha — um assistente com dado não
 * salvo pode querer confirmar antes.
 */
@Directive({
  selector: '[appOverlayHost]',
  host: {
    '(keydown)': 'onKeydown($event)',
  },
})
export class OverlayHost implements OnDestroy {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /**
   * Onde o foco entra. Por padrão é o primeiro controle da sobreposição, o que serve para
   * um formulário; um diálogo destrutivo prefere apontar para o botão de cancelar, para
   * que `Enter` reflexivo não confirme a ação.
   */
  readonly initialFocus = input<HTMLElement | null>(null, { alias: 'appOverlayHostInitialFocus' });

  /**
   * Se a sobreposição está aberta. O padrão serve para quem nasce e morre com um
   * `@if (open)`: existir já significa estar aberta. O drawer de navegação continua no DOM
   * o tempo todo e precisa dizer quando está aberto — se a armadilha de foco valesse
   * sempre, o teclado ficaria preso no menu recolhido de uma tela grande.
   */
  readonly active = input(true, { alias: 'appOverlayHostActive' });

  readonly dismissed = output<void>();

  private previouslyFocused: HTMLElement | null = null;

  constructor() {
    effect(() => {
      const active = this.active();
      untracked(() => (active ? this.enter() : this.leave()));
    });
  }

  ngOnDestroy(): void {
    this.leave();
  }

  private enter(): void {
    if (this.previouslyFocused) return;

    this.previouslyFocused = document.activeElement as HTMLElement | null;

    // `queueMicrotask` dá tempo de o conteúdo projetado existir antes de procurar foco.
    queueMicrotask(() => this.focusFirst());
  }

  private leave(): void {
    const opener = this.previouslyFocused;
    this.previouslyFocused = null;
    opener?.focus?.();
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (!this.active()) return;

    if (event.key === 'Escape') {
      event.stopPropagation();
      this.dismissed.emit();
      return;
    }

    if (event.key === 'Tab') this.trapTab(event);
  }

  private focusable(): HTMLElement[] {
    const all = Array.from(
      this.host.nativeElement.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTOR),
    );

    // Um controle escondido por `@if` já saiu do DOM; o que sobra escondido é o que está
    // sob `display: none` — sem retângulo de layout. `offsetParent` não serve aqui porque
    // é nulo também para descendentes de `position: fixed`, que é justamente o caso.
    const rendered = all.filter((element) => element.getClientRects().length > 0);

    // Ambiente de teste não calcula layout e reporta zero retângulos para tudo. Filtrar
    // ali esvaziaria a armadilha — e sem layout também não há nada escondido para filtrar.
    return rendered.length > 0 ? rendered : all;
  }

  private focusFirst(): void {
    const preferred = this.initialFocus();
    if (preferred && this.host.nativeElement.contains(preferred)) {
      preferred.focus();
      return;
    }

    const candidates = this.focusable();

    if (candidates.length > 0) {
      candidates[0].focus();
      return;
    }

    // Sobreposição sem controle algum: o próprio contêiner recebe o foco para que o
    // leitor de tela anuncie o conteúdo.
    this.host.nativeElement.tabIndex = -1;
    this.host.nativeElement.focus();
  }

  private trapTab(event: KeyboardEvent): void {
    const candidates = this.focusable();
    if (candidates.length === 0) return;

    const first = candidates[0];
    const last = candidates[candidates.length - 1];
    const active = document.activeElement;

    if (event.shiftKey && (active === first || !this.host.nativeElement.contains(active))) {
      event.preventDefault();
      last.focus();
      return;
    }

    if (!event.shiftKey && active === last) {
      event.preventDefault();
      first.focus();
    }
  }
}
