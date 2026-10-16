import {
  Component,
  ElementRef,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';

import { UserPreferencesService } from '@core/preferences/user-preferences.service';

import { FormControlBase } from '../form-control-base';
import { FormField } from '../form-field/form-field';

/** Distância entre o campo e o calendário aberto, igual à do `Listbox`. */
const TRIGGER_GAP = 6;
const CALENDAR_WIDTH = 288;
const CALENDAR_HEIGHT = 336;

interface CalendarPosition {
  top: number;
  left: number;
  above: boolean;
}

interface DayCell {
  /** `yyyy-mm-dd`, o mesmo formato do valor do controle. */
  readonly iso: string;
  readonly day: number;
  readonly outside: boolean;
  readonly today: boolean;
  readonly selected: boolean;
  readonly disabled: boolean;
}

const WEEKDAYS = ['dom', 'seg', 'ter', 'qua', 'qui', 'sex', 'sáb'] as const;

/**
 * Campo de data com calendário do próprio Design System.
 *
 * Mesmo motivo do `Listbox`, e o problema era literalmente o mesmo: o `<input type="date">`
 * delega o calendário ao navegador, que o desenha com a cara do sistema operacional. Era a
 * última superfície do produto que não obedecia aos tokens — fundo branco, tipografia do
 * Windows e cantos retos no meio de uma tela escura.
 *
 * O `<input>` continua sendo `type="date"`, e isso é deliberado: preserva a digitação com
 * máscara e validação nativas, o formato pela locale, e o teclado numérico no celular. O que
 * sai é apenas o ÍCONE que abre o calendário do navegador (`::-webkit-calendar-picker-indicator`),
 * substituído por um botão que abre este. Nada do que o controle nativo faz bem foi jogado fora.
 *
 * O valor trafega como `yyyy-mm-dd`, o mesmo formato que o input nativo usa — então não há
 * conversão de fuso no meio do caminho, que é onde datas costumam andar um dia para trás. O
 * único ponto que depende de fuso é "hoje", que sai da preferência do usuário, igual aos pipes
 * de data.
 */
@Component({
  selector: 'app-date-field',
  imports: [FormField],
  templateUrl: './date-field.html',
  styleUrl: './date-field.scss',
  host: {
    '(document:pointerdown)': 'onDocumentPointerDown($event)',
    '(window:resize)': 'reposition()',
    '(window:scroll)': 'reposition()',
  },
})
export class DateField extends FormControlBase<string> {
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly preferences = inject(UserPreferencesService, { optional: true });

  private readonly triggerRef = viewChild<ElementRef<HTMLButtonElement>>('trigger');
  private readonly gridRef = viewChild<ElementRef<HTMLElement>>('grid');

  protected readonly open = signal(false);
  protected readonly position = signal<CalendarPosition | null>(null);

  /** Mês que o calendário mostra. Não é o valor: navegar não escolhe. */
  protected readonly viewMonth = signal(this.todayIso().slice(0, 7));

  /** Dia sob o cursor de teclado. `aria-activedescendant` aponta para ele. */
  protected readonly activeIso = signal('');

  protected readonly weekdays = WEEKDAYS;

  /** Limites do intervalo aceito, iguais aos do input nativo. */
  readonly min = input<string | null>(null);
  readonly max = input<string | null>(null);

  protected readonly monthLabel = computed(() => {
    const [year, month] = this.viewMonth().split('-').map(Number);
    // `timeZone: 'UTC'` porque a data ancora e construida em UTC. Sem isso o formatador usa o
    // fuso local e 1o de maio UTC vira 30 de abril em Sao Paulo — o mes inteiro aparecia
    // deslocado. Mesmo cuidado dos pipes de data.
    const label = new Intl.DateTimeFormat('pt-BR', {
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }).format(new Date(Date.UTC(year ?? 1970, (month ?? 1) - 1, 1)));
    return label.charAt(0).toLocaleUpperCase('pt-BR') + label.slice(1);
  });

  /**
   * As seis semanas do mês em vista.
   *
   * Seis sempre, e não "as que couberem": um calendário que muda de altura ao trocar de mês
   * faz o conteúdo abaixo dele pular, e o botão que a pessoa ia clicar sai do lugar.
   */
  protected readonly weeks = computed<readonly (readonly DayCell[])[]>(() => {
    const [year, month] = this.viewMonth().split('-').map(Number);
    const first = new Date(Date.UTC(year ?? 1970, (month ?? 1) - 1, 1));
    const start = new Date(first);
    start.setUTCDate(1 - first.getUTCDay());

    const today = this.todayIso();
    const selected = this.value() ?? '';
    const min = this.min();
    const max = this.max();

    const rows: DayCell[][] = [];
    const cursor = new Date(start);

    for (let week = 0; week < 6; week += 1) {
      const row: DayCell[] = [];
      for (let day = 0; day < 7; day += 1) {
        const iso = cursor.toISOString().slice(0, 10);
        row.push({
          iso,
          day: cursor.getUTCDate(),
          outside: iso.slice(0, 7) !== this.viewMonth(),
          today: iso === today,
          selected: iso === selected,
          disabled: (!!min && iso < min) || (!!max && iso > max),
        });
        cursor.setUTCDate(cursor.getUTCDate() + 1);
      }
      rows.push(row);
    }

    return rows;
  });

  // ---------------------------------------------------------------- abertura

  protected toggle(): void {
    if (this.disabled()) return;
    if (this.open()) {
      this.close();
    } else {
      this.openCalendar();
    }
  }

  protected openCalendar(): void {
    const current = this.value();
    const anchor = current || this.todayIso();
    this.viewMonth.set(anchor.slice(0, 7));
    this.activeIso.set(anchor);
    this.open.set(true);
    this.position.set(this.measure());
    queueMicrotask(() => this.gridRef()?.nativeElement.focus());
  }

  protected close(restoreFocus = true): void {
    if (!this.open()) return;
    this.open.set(false);
    this.touch();
    if (restoreFocus) this.triggerRef()?.nativeElement.focus();
  }

  protected onDocumentPointerDown(event: Event): void {
    if (!this.open()) return;
    const target = event.target as Node | null;
    const insideHost = target ? this.host.nativeElement.contains(target) : false;
    const insideGrid = target ? !!this.gridRef()?.nativeElement.closest('body')?.contains(target) : false;
    if (!insideHost && !insideGrid) this.close(false);
  }

  protected reposition(): void {
    if (this.open()) this.position.set(this.measure());
  }

  // ---------------------------------------------------------------- escolha

  protected choose(cell: DayCell): void {
    if (cell.disabled) return;
    this.emit(cell.iso);
    this.close();
  }

  protected chooseToday(): void {
    this.emit(this.todayIso());
    this.close();
  }

  protected clear(): void {
    this.emit(null);
    this.close();
  }

  protected shiftMonth(months: number): void {
    const [year, month] = this.viewMonth().split('-').map(Number);
    const next = new Date(Date.UTC(year ?? 1970, (month ?? 1) - 1 + months, 1));
    this.viewMonth.set(next.toISOString().slice(0, 7));
  }

  // ---------------------------------------------------------------- teclado

  /**
   * Navegação conforme o padrão APG de grade de datas: seta anda um dia, PageUp/PageDown
   * trocam de mês, Home/End vão para as pontas da semana. Sem isso a grade seria alcançável
   * por Tab célula a célula — 42 tabuladas para atravessar um mês.
   */
  protected onGridKeydown(event: KeyboardEvent): void {
    const step = (days: number): void => {
      const next = new Date(`${this.activeIso()}T00:00:00Z`);
      next.setUTCDate(next.getUTCDate() + days);
      const iso = next.toISOString().slice(0, 10);
      this.activeIso.set(iso);
      this.viewMonth.set(iso.slice(0, 7));
    };

    switch (event.key) {
      case 'ArrowRight': step(1); break;
      case 'ArrowLeft': step(-1); break;
      case 'ArrowDown': step(7); break;
      case 'ArrowUp': step(-7); break;
      case 'Home': step(-new Date(`${this.activeIso()}T00:00:00Z`).getUTCDay()); break;
      case 'End': step(6 - new Date(`${this.activeIso()}T00:00:00Z`).getUTCDay()); break;
      case 'PageUp': this.shiftMonth(-1); this.stepIntoView(-1); break;
      case 'PageDown': this.shiftMonth(1); this.stepIntoView(1); break;
      case 'Enter':
      case ' ': {
        const cell = this.weeks().flat().find((candidate) => candidate.iso === this.activeIso());
        if (cell) this.choose(cell);
        break;
      }
      case 'Escape':
        this.close();
        break;
      default:
        return;
    }

    event.preventDefault();
  }

  /** Depois de trocar de mês pelo teclado, o cursor acompanha em vez de ficar para trás. */
  private stepIntoView(months: number): void {
    const current = new Date(`${this.activeIso()}T00:00:00Z`);
    const moved = new Date(Date.UTC(current.getUTCFullYear(), current.getUTCMonth() + months, 1));
    const lastDay = new Date(Date.UTC(moved.getUTCFullYear(), moved.getUTCMonth() + 1, 0)).getUTCDate();
    moved.setUTCDate(Math.min(current.getUTCDate(), lastDay));
    this.activeIso.set(moved.toISOString().slice(0, 10));
  }

  // ---------------------------------------------------------------- apoio

  protected cellId(iso: string): string {
    return `${this.controlId()}-day-${iso}`;
  }

  protected dayLabel(cell: DayCell): string {
    return new Intl.DateTimeFormat('pt-BR', { dateStyle: 'full', timeZone: 'UTC' }).format(
      new Date(`${cell.iso}T00:00:00Z`),
    );
  }

  /** "Hoje" no fuso do usuário — a mesma fonte que os pipes de data usam. */
  private todayIso(): string {
    const timeZone = this.preferences?.preferences().timeZone ?? 'America/Sao_Paulo';
    return new Intl.DateTimeFormat('en-CA', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      timeZone,
    }).format(new Date());
  }

  /**
   * Coordenada de viewport, e não do documento: o campo aparece dentro de barra de filtro e de
   * tabela, que têm `overflow: auto` — em posicionamento absoluto o calendário seria recortado.
   * Mesma decisão, e mesmo motivo, do `Listbox`.
   */
  private measure(): CalendarPosition {
    const trigger = this.triggerRef()?.nativeElement;
    if (!trigger) return { top: 0, left: 0, above: false };

    const rect = trigger.getBoundingClientRect();
    const below = window.innerHeight - rect.bottom - TRIGGER_GAP - 8;
    const flip = below < CALENDAR_HEIGHT && rect.top - TRIGGER_GAP - 8 > below;
    const left = Math.min(
      Math.max(8, rect.right - CALENDAR_WIDTH),
      Math.max(8, window.innerWidth - CALENDAR_WIDTH - 8),
    );

    return {
      top: flip ? rect.top - TRIGGER_GAP - CALENDAR_HEIGHT : rect.bottom + TRIGGER_GAP,
      left,
      above: flip,
    };
  }
}
