import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, map, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { ProposalsService } from '@features/proposals/services/proposals.service';
import { EntityAttachmentsPanel } from '@shared/entity-context/components/entity-attachments-panel/entity-attachments-panel';
import { EntityNotesPanel } from '@shared/entity-context/components/entity-notes-panel/entity-notes-panel';
import { EntityTimelinePanel } from '@shared/entity-context/components/entity-timeline-panel/entity-timeline-panel';
import type { EntityContext } from '@shared/entity-context/models/entity-context.model';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';

import { EstimateStatusBadge } from '../../components/estimate-status-badge/estimate-status-badge';
import { PricingSummary } from '../../components/pricing-summary/pricing-summary';
import type { EstimateDetailsDto, EstimateLineDto } from '../../models/estimates.models';
import { EstimatesService } from '../../services/estimates.service';

@Component({
  selector: 'app-estimate-detail-page',
  imports: [
    EntityAttachmentsPanel,
    EntityNotesPanel,
    EntityTimelinePanel,
    ConfirmDialog,
    ErrorState,
    EstimateStatusBadge,
    LoadingState,
    MoneyPipe,
    OwnerAvatar,
    PageHeader,
    PricingSummary,
    RouterLink,
  ],
  templateUrl: './estimate-detail.html',
  styleUrl: './estimate-detail.scss',
})
export class EstimateDetailPage {
  private readonly estimates = inject(EstimatesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly opportunities = inject(OpportunitiesService);
  private readonly users = inject(UsersLookupService);
  private readonly proposals = inject(ProposalsService);
  protected readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly loading = signal(true);
  protected readonly actionLoading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly estimate = signal<EstimateDetailsDto | null>(null);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);
  protected readonly opportunityOwnerId = signal<string | null>(null);
  protected readonly opportunityTitle = signal<string | null>(null);
  protected readonly deleteOpen = signal(false);
  protected readonly approveOpen = signal(false);
  protected readonly cloneOpen = signal(false);
  protected readonly reordering = signal(false);
  protected readonly draggingLineId = signal<string | null>(null);

  /** Reordenar é edição de rascunho: a aprovada é o documento que a proposta cita. */
  protected readonly canReorder = computed(
    () =>
      !this.isApproved() &&
      this.auth.can('estimates.write') &&
      (this.estimate()?.lines?.length ?? 0) > 1,
  );

  /** Aprovada é histórico: nem as linhas nem os totais mudam de novo. */
  protected readonly isApproved = computed(() => this.estimate()?.status === 'Approved');

  /** O que o nome da oportunidade diz e o id não: de que negócio isto é. */
  protected readonly opportunityLabel = computed(
    () => this.opportunityTitle() ?? 'Abrir oportunidade',
  );
  protected readonly context = computed<EntityContext>(() => ({
    entityType: 'Estimate',
    entityId: this.id,
    label: `Estimativa v${this.estimate()?.version ?? ''}`.trim(),
  }));

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.load();
  }

  /**
   * Congela a estimativa.
   *
   * Passou a usar o diálogo do Design System em vez do `confirm()` nativo: a decisão precisa
   * dizer o que acontece — e "Aprovar esta estimativa?" em uma caixa cinza do navegador não
   * diz que a partir dali nada mais muda.
   *
   * A versão vai junto. Aprovar é decidir olhando números: se alguém editou o rascunho depois
   * que a tela carregou, aprovar às cegas congelaria um valor que quem aprovou nunca viu.
   */
  protected approve(): void {
    if (!this.id) return;

    this.approveOpen.set(false);
    this.actionLoading.set(true);
    this.estimates
      .approve(this.id, this.estimate()?.rowVersion ?? null)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível aprovar', this.explainFailure(error));
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((estimate) => {
        if (estimate) {
          this.estimate.set(estimate);
          this.toasts.success('Estimativa aprovada', 'O snapshot comercial foi preservado.');
        }
      });
  }

  protected clone(): void {
    if (!this.id) return;

    this.cloneOpen.set(false);
    this.actionLoading.set(true);
    this.estimates
      .clone(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível clonar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((estimate) => {
        if (estimate?.id) {
          this.toasts.success('Estimativa clonada', 'Um novo rascunho foi criado.');
          void this.router.navigate(['/app/estimates', estimate.id]);
        }
      });
  }

  protected deleteEstimate(): void {
    this.deleteOpen.set(false);
    this.actionLoading.set(true);
    this.estimates
      .delete(this.id)
      .pipe(
        map(() => true),
        catchError(() => {
          this.toasts.error(
            'Não foi possível excluir',
            'A estimativa pode estar vinculada a uma proposta.',
          );
          return of(false);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((deleted) => {
        if (!deleted) return;
        this.toasts.success(
          'Estimativa excluída',
          'Ela saiu da operação e foi preservada no banco.',
        );
        void this.router.navigate(['/app/estimates'], { replaceUrl: true });
      });
  }

  protected dateLabel(value: string | null | undefined): string {
    if (!value) return '-';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '-';

    return date.toLocaleDateString('pt-BR', {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
    });
  }

  protected dateTimeLabel(value: string | null | undefined): string {
    if (!value) return '-';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '-';

    return date
      .toLocaleString('pt-BR', {
        day: '2-digit',
        month: 'short',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
      })
      .replace('.', '');
  }

  /**
   * O total de horas é o do servidor.
   *
   * Antes era refeito aqui somando as linhas. Duas somas do mesmo número são duas chances de
   * discordar — e quando discordassem, nenhuma das duas teria autoridade.
   */
  protected totalHours(estimate: EstimateDetailsDto): number {
    return estimate.totalHours ?? 0;
  }

  protected startDrag(event: DragEvent, line: EstimateLineDto): void {
    if (!this.canReorder() || !line.id) {
      event.preventDefault();
      return;
    }

    this.draggingLineId.set(line.id);
    event.dataTransfer?.setData('text/plain', line.id);
    if (event.dataTransfer) event.dataTransfer.effectAllowed = 'move';
  }

  protected dragOver(event: DragEvent, line: EstimateLineDto): void {
    if (!this.draggingLineId() || this.draggingLineId() === line.id) return;
    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
  }

  protected drop(event: DragEvent, target: EstimateLineDto): void {
    event.preventDefault();
    const draggedId = this.draggingLineId();
    this.draggingLineId.set(null);
    if (!draggedId || !target.id || draggedId === target.id) return;

    this.moveTo(draggedId, this.lineIds().indexOf(target.id));
  }

  protected endDrag(): void {
    this.draggingLineId.set(null);
  }

  /**
   * Reordenar pelo teclado.
   *
   * Arrastar é a interação rápida, não a única: sem este caminho a ordem do orçamento ficaria
   * inacessível para quem não usa mouse. Só subir e descer já produz qualquer permutação;
   * início e fim existem porque mover a última linha para o topo de uma composição de doze
   * itens não deveria custar onze cliques.
   */
  protected move(line: EstimateLineDto, to: 'up' | 'down' | 'top' | 'bottom'): void {
    if (!line.id) return;

    const ids = this.lineIds();
    const index = ids.indexOf(line.id);
    if (index < 0) return;

    const target =
      to === 'up' ? index - 1 : to === 'down' ? index + 1 : to === 'top' ? 0 : ids.length - 1;

    this.moveTo(line.id, target);
  }

  /** O nome da linha para o rótulo do botão: "Mover para cima" sozinho não diz o quê. */
  protected lineLabel(line: EstimateLineDto): string {
    return line.description || line.laborRoleName || 'linha sem descrição';
  }

  protected lineIds(): readonly string[] {
    return (this.estimate()?.lines ?? []).map((line) => line.id ?? '').filter(Boolean);
  }

  protected linePosition(line: EstimateLineDto): number {
    return line.id ? this.lineIds().indexOf(line.id) : -1;
  }

  /**
   * Aplica a ordem nova na tela e a manda para a API.
   *
   * Otimista, e com volta: a lista responde na hora, e se o servidor recusar ela volta ao
   * estado anterior. Uma ordem falsa na tela é pior do que a recusa — a pessoa fecharia a
   * página achando que salvou.
   */
  private moveTo(lineId: string, toIndex: number): void {
    const estimate = this.estimate();
    const previous = estimate?.lines ?? [];
    const fromIndex = this.lineIds().indexOf(lineId);

    if (!estimate || fromIndex < 0 || toIndex < 0 || toIndex >= previous.length) return;
    if (fromIndex === toIndex || this.reordering()) return;

    const reordered = [...previous];
    const [moved] = reordered.splice(fromIndex, 1);
    reordered.splice(toIndex, 0, moved);

    this.estimate.set({ ...estimate, lines: reordered });
    this.reordering.set(true);

    this.estimates
      .reorderLines(
        this.id,
        reordered.map((line) => line.id ?? ''),
        estimate.rowVersion ?? null,
      )
      .pipe(
        catchError((error: unknown) => {
          this.estimate.set({ ...estimate, lines: previous });
          this.toasts.error('Não foi possível salvar a ordem', this.explainFailure(error));
          return of(null);
        }),
        finalize(() => this.reordering.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        // A resposta da API é a verdade, inclusive a `rowVersion` nova: sem ela o próximo
        // arrasto conflitaria com a gravação que acabou de acontecer.
        this.estimate.set(updated);
      });
  }

  /** Quantos itens estão recolhidos, para o resumo não obrigar a abrir só para descobrir. */
  protected scopeSummary(estimate: EstimateDetailsDto): string {
    const assumptions = estimate.assumptions?.length ?? 0;
    const outOfScope = estimate.outOfScope?.length ?? 0;
    const notes = estimate.notes ? 1 : 0;
    const total = assumptions + outOfScope + notes;

    if (total === 0) return 'nada registrado';

    const parts: string[] = [];
    if (assumptions > 0) parts.push(`${assumptions} premissa${assumptions === 1 ? '' : 's'}`);
    if (outOfScope > 0) parts.push(`${outOfScope} fora de escopo`);
    if (notes > 0) parts.push('notas');

    return parts.join(' · ');
  }

  /** Gera a proposta a partir desta estimativa, preservando snapshot e ordem das linhas. */
  protected createProposal(): void {
    if (!this.id) return;

    this.actionLoading.set(true);
    this.proposals
      .createFromEstimate({ estimateId: this.id })
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível gerar a proposta', this.explainFailure(error));
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (!proposal?.id) return;
        this.toasts.success(
          'Proposta gerada',
          'Ela nasceu com as linhas, os valores e a ordem desta estimativa.',
        );
        void this.router.navigate(['/app/proposals', proposal.id]);
      });
  }

  /** A recusa da API já vem explicada; repassá-la diz o que fazer em vez de só negar. */
  private explainFailure(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const message = (error.error as { message?: string } | null)?.message;
      if (error.status === 409) {
        return (
          message ??
          'A estimativa mudou desde que a tela foi aberta. Recarregue para ver a versão atual.'
        );
      }
      if (message) return message;
    }

    return 'Recarregue a página e tente novamente.';
  }

  protected code(estimate: EstimateDetailsDto): string {
    const compactId = estimate.id?.replace(/-/g, '').slice(-4).toUpperCase();
    return `EST-${compactId || String(estimate.version ?? 1).padStart(4, '0')}`;
  }

  protected ownerLabel(): string {
    const ownerId = this.ownerId();
    if (!ownerId) return 'Sem responsável';
    return (
      this.ownerOptions().find((owner) => owner.id === ownerId)?.label ??
      'Responsável não encontrado'
    );
  }

  protected ownerId(): string | null {
    return this.estimate()?.ownerUserId ?? this.opportunityOwnerId();
  }

  protected ownerEmail(): string {
    return this.ownerOption()?.email ?? '';
  }

  protected ownerRoles(): readonly string[] {
    return this.ownerOption()?.roles ?? [];
  }

  protected ownerOption(): OwnerOption | undefined {
    const ownerId = this.ownerId();
    return ownerId ? this.ownerOptions().find((owner) => owner.id === ownerId) : undefined;
  }

  private load(): void {
    this.estimates
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a estimativa.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((estimate) => {
        this.estimate.set(estimate);
        if (estimate?.opportunityId) {
          this.loadOpportunityOwner(estimate.opportunityId);
        }
      });
  }

  private loadOpportunityOwner(opportunityId: string): void {
    this.opportunities
      .getByIdSilently(opportunityId)
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((opportunity) => {
        this.opportunityOwnerId.set(opportunity?.ownerUserId ?? null);
        // O id da oportunidade aparecia cru em duas partes da tela. Um GUID não diz de que
        // negócio a estimativa é, que é a única coisa que o leitor quer saber ali.
        this.opportunityTitle.set(opportunity?.title ?? null);
      });
  }
}
