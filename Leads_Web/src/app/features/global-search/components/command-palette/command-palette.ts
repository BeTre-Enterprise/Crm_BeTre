import {
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, of, switchMap } from 'rxjs';

import type { GlobalSearchEntityType, GlobalSearchHitDto } from '@core/api/generated';
import { GlobalSearchService } from '@core/search/global-search.service';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

import { ENTITY_TYPE_BADGES, ENTITY_TYPE_LABELS } from './global-search-types';

/** O termo mínimo que a API aceita; abaixo disso ela não consulta nada. */
const MINIMUM_QUERY = 2;

export interface PaletteGroup {
  readonly type: GlobalSearchEntityType;
  readonly label: string;
  readonly hits: readonly GlobalSearchHitDto[];
}

/**
 * O título partido em três: antes do trecho que bateu, o trecho, e o resto.
 *
 * Três pedaços fixos, e não uma lista: a lista obrigava um `@for` com `@if` dentro, e o
 * Angular colapsava as quebras de linha do template em espaços — "Segredo Ltda" saía escrito
 * "Seg redo Ltda", no texto e no leitor de tela.
 *
 * O destaque é montado aqui, e não pela API: ela diz **onde** bateu (`matches`), e a tela
 * decide como mostrar. Mandar marcação pronta pelo contrato transformaria uma resposta de
 * dados numa resposta de HTML, e um nome de empresa com `<` viraria problema de escape.
 */
export interface TitleParts {
  readonly before: string;
  readonly match: string;
  readonly after: string;
}

/**
 * A paleta de comandos: encontrar e abrir um registro sem sair do que se estava fazendo.
 *
 * O que ela substitui era uma lista solta dentro do cabeçalho, sem teclado nenhum: os
 * resultados eram botões com `aria-selected="false"` fixo, seta não fazia nada, `Enter` não
 * abria nada, e quem não usa mouse simplesmente não usava a busca.
 *
 * Três decisões que valem registro:
 *
 * - **O ranking é da API.** A tela agrupa por tipo preservando a ordem recebida e não
 *   reordena nada. Uma segunda fórmula aqui divergiria da primeira no dia seguinte.
 * - **A rota vem em `actionUrl`.** A tela não monta caminho: quando montava, três tipos
 *   levavam a 404.
 * - **Nada é guardado entre buscas.** Sem histórico de recentes, não há o que vazar de um
 *   usuário para o próximo na mesma máquina; fechar a paleta zera o termo e os resultados.
 */
@Component({
  selector: 'app-command-palette',
  imports: [OverlayHost],
  templateUrl: './command-palette.html',
  styleUrl: './command-palette.scss',
})
export class CommandPalette {
  private readonly search = inject(GlobalSearchService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly open = input(false);
  readonly closed = output<void>();

  private readonly inputRef = viewChild<ElementRef<HTMLInputElement>>('queryInput');

  protected readonly query = signal('');
  protected readonly loading = signal(false);
  protected readonly failed = signal(false);
  protected readonly hits = signal<readonly GlobalSearchHitDto[]>([]);
  protected readonly skipped = signal<readonly GlobalSearchEntityType[]>([]);
  protected readonly activeIndex = signal(0);

  protected readonly groups = computed<readonly PaletteGroup[]>(() => {
    const byType = new Map<GlobalSearchEntityType, GlobalSearchHitDto[]>();
    // A ordem dos grupos é a ordem em que o primeiro resultado de cada tipo chegou: o
    // ranking é da API, e reagrupar não pode reordenar.
    for (const hit of this.hits()) {
      const bucket = byType.get(hit.entityType);
      if (bucket) bucket.push(hit);
      else byType.set(hit.entityType, [hit]);
    }

    return [...byType].map(([type, hits]) => ({
      type,
      label: ENTITY_TYPE_LABELS[type],
      hits,
    }));
  });

  /** A lista achatada, na mesma ordem em que a tela desenha — é sobre ela que a seta anda. */
  protected readonly flattened = computed(() => this.groups().flatMap((group) => group.hits));

  protected readonly tooShort = computed(() => this.query().trim().length < MINIMUM_QUERY);

  protected readonly skippedLabel = computed(() => {
    const types = this.skipped();
    if (types.length === 0) return '';
    return `Alguns tipos não aparecem aqui porque seu acesso não os inclui: ${types
      .map((type) => ENTITY_TYPE_LABELS[type])
      .join(', ')}.`;
  });

  constructor() {
    effect(() => {
      if (this.open()) {
        // O foco entra no campo; a armadilha e o retorno de foco são do `OverlayHost`.
        queueMicrotask(() => this.inputRef()?.nativeElement.focus());
      } else {
        this.reset();
      }
    });

    toObservable(this.query)
      .pipe(
        debounceTime(220),
        distinctUntilChanged(),
        switchMap((raw) => {
          const term = raw.trim();
          if (term.length < MINIMUM_QUERY) {
            this.loading.set(false);
            this.failed.set(false);
            return of(null);
          }

          this.loading.set(true);
          this.failed.set(false);
          // `switchMap` cancela a busca anterior: a resposta de um termo já abandonado nunca
          // chega a ser desenhada sobre o termo novo.
          return this.search.search(term, 15).pipe(
            catchError(() => {
              this.failed.set(true);
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => {
        this.loading.set(false);
        this.hits.set(response?.items ?? []);
        this.skipped.set(response?.skippedForPermission ?? []);
        this.activeIndex.set(0);
      });
  }

  protected onInput(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }

  protected onKeydown(event: KeyboardEvent): void {
    const total = this.flattened().length;

    switch (event.key) {
      case 'ArrowDown':
        if (total === 0) return;
        event.preventDefault();
        this.activeIndex.update((index) => (index + 1) % total);
        return;
      case 'ArrowUp':
        if (total === 0) return;
        event.preventDefault();
        this.activeIndex.update((index) => (index - 1 + total) % total);
        return;
      case 'Home':
        if (total === 0) return;
        event.preventDefault();
        this.activeIndex.set(0);
        return;
      case 'End':
        if (total === 0) return;
        event.preventDefault();
        this.activeIndex.set(total - 1);
        return;
      case 'Enter': {
        const hit = this.flattened()[this.activeIndex()];
        if (!hit) return;
        event.preventDefault();
        this.choose(hit);
        return;
      }
      default:
        return;
    }
  }

  protected choose(hit: GlobalSearchHitDto): void {
    void this.router.navigateByUrl(hit.actionUrl);
    this.close();
  }

  protected close(): void {
    this.closed.emit();
  }

  protected isActive(hit: GlobalSearchHitDto): boolean {
    return this.flattened()[this.activeIndex()]?.id === hit.id;
  }

  protected optionId(hit: GlobalSearchHitDto): string {
    return `palette-option-${hit.entityType}-${hit.id}`;
  }

  protected activeOptionId(): string | null {
    const hit = this.flattened()[this.activeIndex()];
    return hit ? this.optionId(hit) : null;
  }

  protected badge(type: GlobalSearchEntityType): string {
    return ENTITY_TYPE_BADGES[type];
  }

  protected matchLabel(hit: GlobalSearchHitDto): string {
    const match = hit.matches[0];
    if (!match) return '';
    // Só vale contar onde bateu quando não foi no próprio título: repetir "Nome: ACME" ao
    // lado de "ACME" é ruído.
    if (hit.title.toLocaleLowerCase('pt-BR').includes(match.value.toLocaleLowerCase('pt-BR'))) {
      return '';
    }
    return `${match.field}: ${match.value}`;
  }

  /** O título partido, para destacar o que bateu sem injetar marcação. */
  protected titleParts(hit: GlobalSearchHitDto): TitleParts {
    return highlight(hit.title, this.query().trim());
  }

  private reset(): void {
    this.query.set('');
    this.hits.set([]);
    this.skipped.set([]);
    this.activeIndex.set(0);
    this.loading.set(false);
    this.failed.set(false);
  }
}

export function highlight(text: string, term: string): TitleParts {
  const whole = { before: text, match: '', after: '' };
  if (!term) return whole;

  const at = text.toLocaleLowerCase('pt-BR').indexOf(term.toLocaleLowerCase('pt-BR'));
  if (at < 0) return whole;

  return {
    before: text.slice(0, at),
    // A caixa é a do texto, não a do termo: quem digita "acme" continua vendo "ACME".
    match: text.slice(at, at + term.length),
    after: text.slice(at + term.length),
  };
}
