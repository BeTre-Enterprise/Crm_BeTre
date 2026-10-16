import {
  Component,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';

import type { SelectOption } from '../select-option';

/** Distância entre o gatilho e o menu, como manda a anatomia do Design System. */
const TRIGGER_GAP = 6;

/** Teto de altura do menu antes de rolar por dentro. */
const MAX_MENU_HEIGHT = 288;

/** Abaixo disso o menu não cabe: vale mais virar para cima. */
const MIN_MENU_HEIGHT = 160;

/** Lista a partir da qual procurar é mais rápido que percorrer. */
const SEARCH_THRESHOLD = 8;

/** Janela do typeahead: teclas dentro dela formam um termo só. */
const TYPEAHEAD_WINDOW = 600;

interface MenuPosition {
  readonly top: number;
  readonly left: number;
  readonly width: number;
  readonly maxHeight: number;
  readonly above: boolean;
}

/**
 * Seleção de valor único com menu próprio.
 *
 * Existe porque o `<select>` nativo tem um limite conhecido: a lista aberta é desenhada
 * pelo sistema operacional e **não é estilizável**. O controle fechado seguia os tokens do
 * CRM e a lista aberta aparecia com a cara do Windows — a única superfície do produto que
 * não obedecia ao Design System.
 *
 * É um primitive de apresentação e interação, não um `ControlValueAccessor`: quem conversa
 * com o formulário é o `SelectField`, que compõe este componente. Assim a mesma fundação
 * serve depois para combobox e seleção múltipla sem duplicar teclado nem acessibilidade.
 *
 * Segue o padrão APG de *select-only combobox*: o foco fica no gatilho e a opção ativa é
 * anunciada por `aria-activedescendant`. Em lista longa o foco vai para o campo de busca
 * dentro do menu, que assume o papel de combobox enquanto estiver aberto.
 */
@Component({
  selector: 'app-listbox',
  templateUrl: './listbox.html',
  styleUrl: './listbox.scss',
  host: {
    '(document:pointerdown)': 'onDocumentPointerDown($event)',
    '(window:resize)': 'reposition()',
    '(window:scroll)': 'reposition()',
  },
})
export class Listbox {
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly options = input.required<readonly SelectOption[]>();
  readonly value = input<string | null>(null);
  /** Texto do gatilho quando nada está escolhido. */
  readonly placeholder = input<string | null>('Selecione');
  readonly disabled = input(false);
  readonly controlId = input.required<string>();
  readonly invalid = input(false);
  readonly required = input(false);
  readonly describedBy = input<string | null>(null);
  /** Rótulo lido quando o campo não tem `<label>` associado. */
  readonly ariaLabel = input<string | null>(null);

  readonly valueChange = output<string>();
  /** Emitido quando o menu fecha: é o momento em que o campo foi visitado. */
  readonly touched = output<void>();

  private readonly triggerRef = viewChild<ElementRef<HTMLButtonElement>>('trigger');
  private readonly menuRef = viewChild<ElementRef<HTMLElement>>('menu');
  private readonly searchRef = viewChild<ElementRef<HTMLInputElement>>('search');

  protected readonly open = signal(false);
  protected readonly activeIndex = signal(-1);
  protected readonly query = signal('');
  protected readonly position = signal<MenuPosition | null>(null);

  private typeahead = '';
  private typeaheadAt = 0;

  protected readonly searchable = computed(() => this.options().length >= SEARCH_THRESHOLD);

  protected readonly visibleOptions = computed<readonly SelectOption[]>(() => {
    const term = this.query().trim().toLocaleLowerCase('pt-BR');
    if (!term) return this.options();
    return this.options().filter((option) =>
      `${option.label} ${option.description ?? ''}`.toLocaleLowerCase('pt-BR').includes(term),
    );
  });

  protected readonly selected = computed<SelectOption | null>(() => {
    // `''` nao e "nada escolhido": em barra de filtro ele e a opcao "Todos", e precisa
    // aparecer no gatilho como escolha, nao como placeholder apagado.
    const current = this.value() ?? '';
    return this.options().find((option) => option.value === current) ?? null;
  });

  protected readonly triggerLabel = computed(
    () => this.selected()?.label ?? this.placeholder() ?? '',
  );

  protected readonly isPlaceholder = computed(() => !this.selected());

  protected readonly listboxId = computed(() => `${this.controlId()}-listbox`);
  protected readonly searchId = computed(() => `${this.controlId()}-search`);

  protected readonly activeOptionId = computed(() => {
    const index = this.activeIndex();
    const option = this.visibleOptions()[index];
    return option ? this.optionId(option.value) : null;
  });

  constructor() {
    // Fechar quando o campo é desabilitado enquanto aberto evita um menu órfão sobre a tela.
    effect(() => {
      if (this.disabled() && this.open()) this.close({ restoreFocus: false });
    });
  }

  protected optionId(value: string): string {
    // O valor entra no id, então precisa sobreviver a espaço e acento sem colidir.
    return `${this.controlId()}-opt-${value.replace(/[^\w-]/g, '_') || 'vazio'}`;
  }

  protected toggle(): void {
    if (this.disabled()) return;
    if (this.open()) this.close();
    else this.openMenu();
  }

  protected onTriggerKeydown(event: KeyboardEvent): void {
    if (this.disabled()) return;

    if (this.open()) {
      this.onMenuKeydown(event);
      return;
    }

    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp':
      case 'Enter':
      case ' ':
        event.preventDefault();
        this.openMenu(event.key === 'ArrowUp' ? 'last' : 'selected');
        return;
      case 'Home':
      case 'End':
        event.preventDefault();
        this.openMenu(event.key === 'Home' ? 'first' : 'last');
        return;
      default:
        break;
    }

    // Digitar uma letra com o menu fechado escolhe direto, como no select nativo.
    if (event.key.length === 1 && !event.ctrlKey && !event.metaKey && !event.altKey) {
      const match = this.matchTypeahead(event.key);
      if (match) {
        event.preventDefault();
        this.choose(match);
      }
    }
  }

  protected onMenuKeydown(event: KeyboardEvent): void {
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        this.moveActive(1);
        return;
      case 'ArrowUp':
        event.preventDefault();
        this.moveActive(-1);
        return;
      case 'Home':
        event.preventDefault();
        this.setActive(this.firstEnabled(0, 1));
        return;
      case 'End':
        event.preventDefault();
        this.setActive(this.firstEnabled(this.visibleOptions().length - 1, -1));
        return;
      case 'Enter':
        event.preventDefault();
        this.chooseActive();
        return;
      case ' ':
        // No campo de busca o espaço é texto, não seleção.
        if (this.searchable()) return;
        event.preventDefault();
        this.chooseActive();
        return;
      case 'Escape':
        event.preventDefault();
        event.stopPropagation();
        this.close();
        return;
      case 'Tab':
        this.close({ restoreFocus: false });
        return;
      default:
        break;
    }

    if (!this.searchable() && event.key.length === 1 && !event.ctrlKey && !event.metaKey) {
      const match = this.matchTypeahead(event.key);
      if (match) {
        event.preventDefault();
        this.setActive(this.visibleOptions().indexOf(match));
      }
    }
  }

  protected onSearchInput(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
    this.setActive(this.firstEnabled(0, 1));
  }

  protected choose(option: SelectOption): void {
    if (option.disabled) return;
    this.valueChange.emit(option.value);
    this.close();
  }

  protected onDocumentPointerDown(event: PointerEvent): void {
    if (!this.open()) return;
    const target = event.target as Node | null;
    const insideHost = !!target && this.host.nativeElement.contains(target);
    const insideMenu = !!target && !!this.menuRef()?.nativeElement.contains(target);
    if (!insideHost && !insideMenu) this.close({ restoreFocus: false });
  }

  protected reposition(): void {
    if (!this.open()) return;
    this.position.set(this.measure());
  }

  private openMenu(focus: 'selected' | 'first' | 'last' = 'selected'): void {
    this.query.set('');
    this.position.set(this.measure());
    this.open.set(true);

    const options = this.visibleOptions();
    const selectedIndex = options.findIndex((option) => option.value === this.value());
    const start =
      focus === 'last'
        ? this.firstEnabled(options.length - 1, -1)
        : focus === 'first' || selectedIndex < 0
          ? this.firstEnabled(0, 1)
          : selectedIndex;
    this.activeIndex.set(start);

    queueMicrotask(() => {
      // Sem busca o foco permanece no gatilho: quem anuncia a opção ativa é
      // `aria-activedescendant`, e mover o foco quebraria a associação com o rótulo.
      if (this.searchable()) this.searchRef()?.nativeElement.focus();
      this.scrollActiveIntoView();
    });
  }

  private close(options: { restoreFocus?: boolean } = {}): void {
    if (!this.open()) return;
    this.open.set(false);
    this.activeIndex.set(-1);
    this.query.set('');
    this.touched.emit();
    if (options.restoreFocus !== false) this.triggerRef()?.nativeElement.focus();
  }

  private chooseActive(): void {
    const option = this.visibleOptions()[this.activeIndex()];
    if (option) this.choose(option);
  }

  private moveActive(step: number): void {
    const options = this.visibleOptions();
    if (!options.length) return;
    const from = this.activeIndex();
    const start = from < 0 ? (step > 0 ? 0 : options.length - 1) : from + step;
    const next = this.firstEnabled(start, step);
    if (next >= 0) this.setActive(next);
  }

  protected setActive(index: number): void {
    this.activeIndex.set(index);
    queueMicrotask(() => this.scrollActiveIntoView());
  }

  /** Primeiro índice habilitado a partir de `from`, andando na direção `step`. */
  private firstEnabled(from: number, step: number): number {
    const options = this.visibleOptions();
    for (let index = from; index >= 0 && index < options.length; index += step) {
      if (!options[index].disabled) return index;
    }
    return -1;
  }

  private matchTypeahead(key: string): SelectOption | null {
    const now = Date.now();
    this.typeahead = now - this.typeaheadAt > TYPEAHEAD_WINDOW ? key : this.typeahead + key;
    this.typeaheadAt = now;

    const term = this.typeahead.toLocaleLowerCase('pt-BR');
    return (
      this.visibleOptions().find(
        (option) => !option.disabled && option.label.toLocaleLowerCase('pt-BR').startsWith(term),
      ) ?? null
    );
  }

  private scrollActiveIntoView(): void {
    const index = this.activeIndex();
    if (index < 0) return;
    const options = this.menuRef()?.nativeElement.querySelectorAll<HTMLElement>('[role="option"]');
    // `scrollIntoView` nao existe em ambiente de teste; a rolagem e conforto, nao contrato.
    options?.[index]?.scrollIntoView?.({ block: 'nearest' });
  }

  /**
   * Medida do menu no momento da abertura.
   *
   * `position: fixed` em vez de absoluto porque o campo pode estar dentro de um container
   * com `overflow: auto` — em barra de filtro e em tabela isso recortaria o menu. Como
   * consequência, a coordenada é de viewport e a camada sai da escala `--z-*`.
   */
  private measure(): MenuPosition {
    const trigger = this.triggerRef()?.nativeElement;
    if (!trigger) return { top: 0, left: 0, width: 0, maxHeight: MAX_MENU_HEIGHT, above: false };

    const rect = trigger.getBoundingClientRect();
    const below = window.innerHeight - rect.bottom - TRIGGER_GAP - 8;
    const above = rect.top - TRIGGER_GAP - 8;
    const flip = below < Math.min(MAX_MENU_HEIGHT, MIN_MENU_HEIGHT) && above > below;
    const room = flip ? above : below;
    const maxHeight = Math.max(120, Math.min(MAX_MENU_HEIGHT, room));

    const width = rect.width;
    const left = Math.min(Math.max(8, rect.left), Math.max(8, window.innerWidth - width - 8));

    return {
      top: flip ? rect.top - TRIGGER_GAP - maxHeight : rect.bottom + TRIGGER_GAP,
      left,
      width,
      maxHeight,
      above: flip,
    };
  }
}
