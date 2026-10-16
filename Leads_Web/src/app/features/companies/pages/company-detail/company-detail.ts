import { Component, DestroyRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { QuickCreateService } from '@features/quick-create/quick-create.service';
import { catchError, finalize, of } from 'rxjs';

import type { CompanyOverview } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { DuplicateCandidatesList } from '@shared/dedupe/components/duplicate-candidates-list/duplicate-candidates-list';
import { MergeWorkbench } from '@shared/dedupe/components/merge-workbench/merge-workbench';
import type { DedupeRecord } from '@shared/dedupe/models/dedupe.models';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { StatusPill } from '@shared/ui/status-pill/status-pill';
import { MoneyValue } from '@shared/ui/value/money-value';
import { EntityAttachmentsPanel } from '@shared/entity-context/components/entity-attachments-panel/entity-attachments-panel';
import { EntityNotesPanel } from '@shared/entity-context/components/entity-notes-panel/entity-notes-panel';
import { EntityTimelinePanel } from '@shared/entity-context/components/entity-timeline-panel/entity-timeline-panel';
import type { EntityContext } from '@shared/entity-context/models/entity-context.model';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { ImportantDatesPanel } from '@shared/relationship/components/important-dates-panel/important-dates-panel';

import {
  CompanyTabs,
  isCompanyTab,
  type CompanyTab,
} from '../../components/company-tabs/company-tabs';
import type { DuplicateCandidateDto } from '../../models/companies.models';
import { CompaniesService } from '../../services/companies.service';
import { ConcurrencyConflictService } from '@core/errors/concurrency-conflict.service';

/**
 * A conta como central de relacionamento.
 *
 * A tela era um detalhe fragmentado: três chamadas em paralelo montando um resumo, e a
 * pessoa descobrindo o estado da conta somando o que via em abas diferentes. As perguntas
 * que ela precisa responder na primeira tela — de quem é, quanto está em jogo, quando foi a
 * última conversa e o que está marcado — não estavam em lugar nenhum.
 *
 * Agora a primeira pintura vem de uma resposta só (`/companies/{id}/overview`), e as seções
 * seguem o trabalho em vez da modelagem.
 */
@Component({
  selector: 'app-company-detail-page',
  imports: [
    CompanyTabs,
    ConfirmDialog,
    DateTimePipe,
    DuplicateCandidatesList,
    EmptyState,
    EntityAttachmentsPanel,
    EntityNotesPanel,
    EntityTimelinePanel,
    ErrorState,
    CanDirective,
    ImportantDatesPanel,
    LoadingState,
    MergeWorkbench,
    MoneyValue,
    PageHeader,
    RouterLink,
    StatusPill,
  ],
  templateUrl: './company-detail.html',
  styleUrl: './company-detail.scss',
})
export class CompanyDetailPage {
  private readonly companies = inject(CompaniesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly concurrencyConflicts = inject(ConcurrencyConflictService);
  private readonly toasts = inject(ToastService);
  private readonly users = inject(UsersLookupService);
  protected readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly overview = signal<CompanyOverview | null>(null);
  private readonly quickCreate = inject(QuickCreateService);
  protected readonly duplicates = signal<readonly DuplicateCandidateDto[]>([]);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly confirmArchive = signal(false);
  protected readonly moreActionsOpen = signal(false);
  protected readonly mergeCandidate = signal<DedupeRecord | null>(null);
  private readonly mergeWorkbench = viewChild(MergeWorkbench);

  /**
   * A aba ativa vive na URL.
   *
   * "Manda o link da aba de propostas dessa conta" é um pedido normal, e sem a aba na URL a
   * resposta é sempre "abre a conta e clica em Comercial".
   */
  protected readonly activeTab = signal<CompanyTab>('summary');

  protected readonly isArchived = computed(() => !!this.overview()?.isArchived);
  protected readonly metrics = computed(() => this.overview()?.metrics ?? null);

  protected readonly entityContext = computed<EntityContext>(() => ({
    entityType: 'Company',
    entityId: this.id,
    label: this.overview()?.name,
  }));

  constructor() {
    // Conflito de edição concorrente recarrega apenas este registro, sem descartar
    // o restante do estado da tela (Leads_Web#1).
    this.concurrencyConflicts.registerReloader(() => this.reload(), this.destroyRef);

    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const tab = params.get('tab');
      this.activeTab.set(isCompanyTab(tab) ? tab : 'summary');
    });

    this.reload();
    this.loadDuplicates();
  }

  protected reload(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.companies
      .overview(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a conta.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((overview) => this.overview.set(overview));
  }

  protected switchTab(tab: CompanyTab): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { tab: tab === 'summary' ? null : tab },
      queryParamsHandling: 'merge',
    });
  }

  protected ownerLabel(ownerId: string | null | undefined): string {
    if (!ownerId) return 'Sem responsável';

    return (
      this.ownerOptions().find((owner) => owner.id === ownerId)?.label ??
      'Responsável não encontrado'
    );
  }

  /**
   * Há quanto tempo alguém tocou a conta.
   *
   * Data absoluta obriga a conta mental. "Há 12 dias" é a informação que decide quem recebe
   * atenção amanhã — e "Nunca trabalhada" é diferente de uma data antiga.
   */
  protected lastTouchLabel(): string {
    const moment = this.metrics()?.lastInteractionAt;
    if (!moment) return 'Nunca trabalhada';

    const days = this.daysSince(moment);
    if (days <= 0) return 'Hoje';
    if (days === 1) return 'Ontem';
    return `Há ${days} dias`;
  }

  protected nextActivityLabel(): string {
    const moment = this.metrics()?.nextActivityAt;
    if (!moment) return 'Nada agendado';

    const days = this.daysSince(moment);
    if (days > 0) return `Atrasada há ${days} dia(s)`;
    if (days === 0) return 'Hoje';

    return new Date(moment).toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' });
  }

  protected probabilityPercent(value: number | null | undefined): number {
    if (value === null || value === undefined || Number.isNaN(Number(value))) return 0;

    const raw = Number(value);
    const ratio = raw > 1 ? raw / 100 : raw;
    return Math.round(Math.min(1, Math.max(0, ratio)) * 100);
  }

  protected loadDuplicates(): void {
    this.companies
      .duplicates(this.id)
      .pipe(
        // Duplicidade que não carregou não é erro da tela: o aviso some, e a conta continua
        // legível. Interromper a leitura por causa disso seria pior do que não avisar.
        catchError(() => of({ candidates: [] })),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => this.duplicates.set(response.candidates ?? []));
  }

  protected toggleMoreActions(): void {
    this.moreActionsOpen.update((open) => !open);
  }

  protected archiveOrUnarchive(): void {
    const request$ = this.isArchived()
      ? this.companies.unarchive(this.id)
      : this.companies.archive(this.id);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      const archived = this.isArchived();
      this.confirmArchive.set(false);
      this.moreActionsOpen.set(false);
      this.toasts.success(
        archived ? 'Empresa desarquivada' : 'Empresa arquivada',
        'Situação da conta atualizada.',
      );
      this.reload();
    });
  }

  protected requestMerge(candidate: DedupeRecord): void {
    this.mergeCandidate.set(candidate);
    this.mergeWorkbench()?.start(candidate);
  }

  protected onMerged(): void {
    this.mergeCandidate.set(null);
    this.loadDuplicates();
    this.reload();
  }

  private daysSince(value: string): number {
    const moment = new Date(value);
    if (Number.isNaN(moment.getTime())) return 0;

    const today = new Date();
    return Math.floor(
      (new Date(today.getFullYear(), today.getMonth(), today.getDate()).getTime() -
        new Date(moment.getFullYear(), moment.getMonth(), moment.getDate()).getTime()) /
        86_400_000,
    );
  }

  /** A empresa já está respondida; a gaveta não pergunta de novo. */
  protected quickCreateContact(): void {
    this.quickCreate.open('contact', {
      companyId: this.id,
      companyName: this.overview()?.name ?? undefined,
    });
  }
}
