import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, finalize, map, of } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';

import { AuthService } from '@core/auth/auth.service';
import { can } from '@core/auth/capabilities';
import { ToastService } from '@core/services/toast.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell } from '@shared/ui/data-table-shell/data-table-shell';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { StatusPill } from '@shared/ui/status-pill/status-pill';

import { ReferenceCatalogForm } from '../../components/reference-catalog-form/reference-catalog-form';
import {
  REFERENCE_CATALOGS,
  REFERENCE_CATALOG_DELETE,
  REFERENCE_CATALOG_WRITE,
  catalogBySlug,
  type ReferenceCatalogDefinition,
  type ReferenceCatalogItem,
  type ReferenceCatalogUpsert,
} from '../../models/reference-catalog.models';
import { ReferenceCatalogsService } from '../../services/reference-catalogs.service';

type ActiveFilter = 'all' | 'active' | 'inactive';

/**
 * A tela única dos cinco catálogos de referência comercial.
 *
 * Origem, motivos, categoria e etapa respondem à mesma pergunta administrativa — "o que
 * pode ser escolhido nesta lista?" — e antes disso cada uma tinha uma tela diferente, ou
 * nenhuma. Uma tela por tabela obriga o administrador a reaprender a mesma lista cinco
 * vezes, e a diferença entre elas nunca foi a interação: foi só a ordem em que nasceram.
 */
@Component({
  selector: 'app-reference-catalog-page',
  imports: [
    ActionButton,
    CanDirective,
    ConfirmDialog,
    DataTableShell,
    PageHeader,
    ReactiveFormsModule,
    ReferenceCatalogForm,
    RouterLink,
    StatusPill,
    TextField,
  ],
  templateUrl: './reference-catalog-page.html',
  styleUrl: './reference-catalog-page.scss',
})
export class ReferenceCatalogPage {
  private readonly catalogs = inject(ReferenceCatalogsService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly auth = inject(AuthService);

  protected readonly tabs = REFERENCE_CATALOGS;
  protected readonly writeCapability = REFERENCE_CATALOG_WRITE;
  protected readonly deleteCapability = REFERENCE_CATALOG_DELETE;

  private readonly slug = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('catalog'))),
    { initialValue: this.route.snapshot.paramMap.get('catalog') },
  );

  protected readonly catalog = computed<ReferenceCatalogDefinition>(
    () => catalogBySlug(this.slug()) ?? REFERENCE_CATALOGS[0],
  );

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly reordering = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly nameError = signal<string | null>(null);
  protected readonly items = signal<readonly ReferenceCatalogItem[]>([]);

  protected readonly search = signal('');
  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly activeFilter = signal<ActiveFilter>('all');

  protected readonly formOpen = signal(false);
  protected readonly editing = signal<ReferenceCatalogItem | null>(null);
  protected readonly deleteTarget = signal<ReferenceCatalogItem | null>(null);
  protected readonly deactivateTarget = signal<ReferenceCatalogItem | null>(null);
  protected readonly draggingId = signal<string | null>(null);

  /**
   * Só o Admin exclui, mas a lista precisa saber disso para não oferecer uma ação que
   * volta 403: botão escondido não é autorização — o backend continua sendo a autoridade —,
   * é não prometer o que não vai acontecer.
   */
  protected readonly canDelete = computed(() => can(this.auth.user(), REFERENCE_CATALOG_DELETE));

  protected readonly visible = computed(() => {
    const term = this.search().trim().toLocaleLowerCase('pt-BR');
    const filter = this.activeFilter();

    return this.items().filter((item) => {
      if (filter === 'active' && !item.isActive) return false;
      if (filter === 'inactive' && item.isActive) return false;
      if (!term) return true;

      return (
        item.name.toLocaleLowerCase('pt-BR').includes(term) ||
        (item.code ?? '').toLocaleLowerCase('pt-BR').includes(term) ||
        (item.description ?? '').toLocaleLowerCase('pt-BR').includes(term)
      );
    });
  });

  protected readonly filtered = computed(
    () => this.search().trim().length > 0 || this.activeFilter() !== 'all',
  );

  /** Arrastar só faz sentido sobre a lista inteira: reordenar um recorte reordena errado. */
  protected readonly canReorder = computed(
    () => this.catalog().hasReorder && !this.filtered() && !this.reordering(),
  );

  constructor() {
    // A troca de aba é navegação, não recarga de página: a lista precisa acompanhar.
    this.searchControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => this.search.set(value ?? ''));

    let loadedFor = '';
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      const current = this.catalog().slug;
      if (current === loadedFor) return;
      loadedFor = current;
      this.resetView();
      this.load();
    });
  }

  protected setSearch(value: string): void {
    this.search.set(value);
    if (this.searchControl.value !== value) this.searchControl.setValue(value);
  }

  protected setFilter(value: ActiveFilter): void {
    this.activeFilter.set(value);
  }

  protected openCreate(): void {
    this.nameError.set(null);
    this.editing.set(null);
    this.formOpen.set(true);
  }

  protected openEdit(item: ReferenceCatalogItem): void {
    this.nameError.set(null);
    this.editing.set(item);
    this.formOpen.set(true);
  }

  protected closeForm(): void {
    this.formOpen.set(false);
    this.editing.set(null);
    this.nameError.set(null);
  }

  protected save(value: ReferenceCatalogUpsert): void {
    const catalog = this.catalog();
    const current = this.editing();
    this.saving.set(true);
    this.nameError.set(null);

    const request = current
      ? this.catalogs.update(catalog.slug, current, value)
      : this.catalogs.create(catalog.slug, value);

    request
      .pipe(
        catchError((error: unknown) => {
          this.nameError.set(this.explainSaveFailure(error, catalog));
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((saved) => {
        if (!saved) return;
        this.toasts.success(
          current
            ? `${this.capitalized(catalog.singular)} atualizada`
            : `${this.capitalized(catalog.singular)} criada`,
          catalog.historyNote,
        );
        this.closeForm();
        this.load();
      });
  }

  protected requestDeactivate(item: ReferenceCatalogItem): void {
    this.deactivateTarget.set(item);
  }

  protected confirmDeactivate(): void {
    const item = this.deactivateTarget();
    if (!item) return;
    const catalog = this.catalog();

    this.catalogs
      .deactivate(catalog.slug, item.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível inativar', `Recarregue a lista e tente novamente.`);
          return of(null);
        }),
        finalize(() => this.deactivateTarget.set(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.replace(updated);
        this.toasts.success(`${this.capitalized(catalog.singular)} inativada`, catalog.historyNote);
      });
  }

  protected activate(item: ReferenceCatalogItem): void {
    const catalog = this.catalog();

    this.catalogs
      .activate(catalog.slug, item.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível reativar', 'Recarregue a lista e tente novamente.');
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.replace(updated);
        this.toasts.success(
          `${this.capitalized(catalog.singular)} reativada`,
          'Ela volta a ser oferecida em registros novos.',
        );
      });
  }

  protected requestDelete(item: ReferenceCatalogItem): void {
    this.deleteTarget.set(item);
  }

  protected readonly deleteImpact = computed<readonly string[]>(() => {
    const catalog = this.catalog();
    return [
      `O registro sai da tabela e não pode ser recuperado pela tela.`,
      `Só passa se nenhum registro em ${catalog.usedBy} apontar para ele.`,
      `Para tirar de circulação sem apagar, use Inativar: ${catalog.historyNote.toLocaleLowerCase('pt-BR')}`,
      'O motivo fica registrado na auditoria — depois da exclusão, é o que sobra para explicar.',
    ];
  });

  protected confirmDelete(reason: string): void {
    const item = this.deleteTarget();
    if (!item) return;
    const catalog = this.catalog();

    this.catalogs
      .remove(catalog.slug, item.id, reason)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível excluir', this.explainDeleteFailure(error, catalog));
          return of('failed' as const);
        }),
        finalize(() => this.deleteTarget.set(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (result === 'failed') return;
        this.items.set(this.items().filter((current) => current.id !== item.id));
        this.toasts.success(
          `${this.capitalized(catalog.singular)} excluída`,
          'O registro nunca tinha sido usado.',
        );
      });
  }

  protected startDrag(event: DragEvent, item: ReferenceCatalogItem): void {
    if (!this.canReorder()) {
      event.preventDefault();
      return;
    }

    this.draggingId.set(item.id);
    event.dataTransfer?.setData('text/plain', item.id);
    if (event.dataTransfer) event.dataTransfer.effectAllowed = 'move';
  }

  protected dragOver(event: DragEvent, item: ReferenceCatalogItem): void {
    if (!this.draggingId() || this.draggingId() === item.id) return;
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
  }

  protected drop(event: DragEvent, target: ReferenceCatalogItem): void {
    event.preventDefault();
    const draggedId = this.draggingId();
    this.draggingId.set(null);
    if (!draggedId || draggedId === target.id) return;

    this.moveTo(
      draggedId,
      this.items().findIndex((item) => item.id === target.id),
    );
  }

  protected endDrag(): void {
    this.draggingId.set(null);
  }

  /**
   * Reordenar pelo teclado. Arrastar é a interação rápida, não a única: sem este caminho a
   * ordem do funil ficaria inacessível para quem não usa mouse.
   */
  protected move(item: ReferenceCatalogItem, offset: -1 | 1): void {
    const index = this.items().findIndex((current) => current.id === item.id);
    if (index < 0) return;
    this.moveTo(item.id, index + offset);
  }

  private moveTo(id: string, toIndex: number): void {
    const previous = [...this.items()];
    const fromIndex = previous.findIndex((item) => item.id === id);
    if (fromIndex < 0 || toIndex < 0 || toIndex >= previous.length || fromIndex === toIndex) return;

    const reordered = [...previous];
    const [moved] = reordered.splice(fromIndex, 1);
    reordered.splice(toIndex, 0, moved);

    // Otimista: a lista responde na hora e volta ao estado anterior se o servidor recusar.
    this.items.set(reordered.map((item, position) => ({ ...item, sortOrder: position + 1 })));
    this.reordering.set(true);

    this.catalogs
      .reorder(reordered.map((item) => item.id))
      .pipe(
        catchError(() => {
          this.items.set(previous);
          this.toasts.error('Não foi possível salvar a ordem', 'A ordem anterior foi restaurada.');
          return of(null);
        }),
        finalize(() => this.reordering.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((items) => {
        if (!items) return;
        this.items.set(items);
        this.toasts.success('Ordem atualizada', 'O funil foi reorganizado.');
      });
  }

  private replace(updated: ReferenceCatalogItem): void {
    this.items.set(this.items().map((current) => (current.id === updated.id ? updated : current)));
  }

  private resetView(): void {
    this.search.set('');
    this.activeFilter.set('all');
    this.closeForm();
    this.deleteTarget.set(null);
    this.deactivateTarget.set(null);
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.catalogs
      .list(this.catalog().slug)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar esta lista. Tente novamente.');
          return of([] as readonly ReferenceCatalogItem[]);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((items) => this.items.set(items));
  }

  /**
   * A API recusa duplicidade com erro de campo. Repetir o texto técnico não ajuda: o que o
   * administrador precisa saber é qual campo colidiu e o que fazer.
   */
  private explainSaveFailure(error: unknown, catalog: ReferenceCatalogDefinition): string {
    if (error instanceof HttpErrorResponse && error.status === 400) {
      return `Já existe ${catalog.article === 'a' ? 'uma' : 'um'} ${catalog.singular} com este nome ou código. Use outro.`;
    }

    return 'Não foi possível salvar. Revise os campos e tente novamente.';
  }

  /**
   * O conflito da API já vem explicado e com a contagem — repassá-lo é melhor do que
   * traduzir para uma frase genérica que perde qual dependência prende o registro.
   */
  private explainDeleteFailure(error: unknown, catalog: ReferenceCatalogDefinition): string {
    if (error instanceof HttpErrorResponse && error.status === 409) {
      const message = (error.error as { message?: string } | null)?.message;
      if (message) return message;
      return `Este registro está em uso por ${catalog.usedBy}. Inative-o em vez de excluir.`;
    }

    return 'Recarregue a lista e tente novamente.';
  }

  private capitalized(value: string): string {
    return value.charAt(0).toLocaleUpperCase('pt-BR') + value.slice(1);
  }
}
