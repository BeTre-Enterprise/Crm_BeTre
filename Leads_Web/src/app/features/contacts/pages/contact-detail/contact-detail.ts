import { Component, DestroyRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type { ContactOverview } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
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
import { CommunicationPreferencesPanel } from '@shared/relationship/components/communication-preferences-panel/communication-preferences-panel';
import { ImportantDatesPanel } from '@shared/relationship/components/important-dates-panel/important-dates-panel';

import { ContactChannels } from '../../components/contact-channels/contact-channels';
import {
  ContactTabs,
  isContactTab,
  type ContactTab,
} from '../../components/contact-tabs/contact-tabs';
import type { DuplicateCandidateDto } from '../../models/contacts.models';
import { ContactsService } from '../../services/contacts.service';
import { ConcurrencyConflictService } from '@core/errors/concurrency-conflict.service';

/**
 * A pessoa, o vínculo e o trabalho em volta dela.
 *
 * A tela dizia o cadastro do contato e parava aí: quem abria não sabia em que negócios essa
 * pessoa estava, quando falaram com ela pela última vez nem o que estava marcado. Para
 * descobrir, era preciso ir para a lista de oportunidades e filtrar — se lembrasse que dava.
 *
 * Agora a primeira tela responde quem é, onde trabalha, quem cuida e qual a próxima ação, com
 * uma resposta só (`/contacts/{id}/overview`), e as seções seguem o que se pergunta sobre uma
 * pessoa em vez da modelagem.
 */
@Component({
  selector: 'app-contact-detail-page',
  imports: [
    CommunicationPreferencesPanel,
    ConfirmDialog,
    ContactChannels,
    ContactTabs,
    DateTimePipe,
    ImportantDatesPanel,
    DuplicateCandidatesList,
    EmptyState,
    EntityAttachmentsPanel,
    EntityNotesPanel,
    EntityTimelinePanel,
    ErrorState,
    CanDirective,
    LoadingState,
    MergeWorkbench,
    MoneyValue,
    PageHeader,
    RouterLink,
    StatusPill,
  ],
  templateUrl: './contact-detail.html',
  styleUrl: './contact-detail.scss',
})
export class ContactDetailPage {
  private readonly contacts = inject(ContactsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly concurrencyConflicts = inject(ConcurrencyConflictService);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly overview = signal<ContactOverview | null>(null);
  protected readonly duplicates = signal<readonly DuplicateCandidateDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly confirmDelete = signal(false);
  protected readonly moreActionsOpen = signal(false);
  protected readonly mergeCandidate = signal<DedupeRecord | null>(null);
  private readonly mergeWorkbench = viewChild(MergeWorkbench);

  /** A aba ativa vive na URL: link para uma seção do contato precisa abrir nela. */
  protected readonly activeTab = signal<ContactTab>('summary');

  protected readonly metrics = computed(() => this.overview()?.metrics ?? null);

  protected readonly entityContext = computed<EntityContext>(() => ({
    entityType: 'Contact',
    entityId: this.id,
    label: this.overview()?.name,
  }));

  constructor() {
    // Conflito de edição concorrente recarrega apenas este registro, sem descartar
    // o restante do estado da tela (Leads_Web#1).
    this.concurrencyConflicts.registerReloader(() => this.reload(), this.destroyRef);

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const tab = params.get('tab');
      this.activeTab.set(isContactTab(tab) ? tab : 'summary');
    });

    this.reload();
    this.loadDuplicates();
  }

  protected reload(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.contacts
      .overview(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o contato.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((overview) => this.overview.set(overview));
  }

  protected switchTab(tab: ContactTab): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { tab: tab === 'summary' ? null : tab },
      queryParamsHandling: 'merge',
    });
  }

  /**
   * Há quanto tempo alguém falou com esta pessoa.
   *
   * Data absoluta obriga a conta mental, e "nunca" não é o mesmo que "faz muito tempo": um
   * contato que ninguém tocou é um problema diferente de um contato esfriando.
   */
  protected lastTouchLabel(): string {
    const moment = this.metrics()?.lastInteractionAt;
    if (!moment) return 'Nunca contatado';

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
    this.contacts
      .duplicates(this.id)
      .pipe(
        // Duplicidade que não carregou não é erro da tela: o aviso some, e o contato continua
        // legível. Interromper a leitura por causa disso seria pior do que não avisar.
        catchError(() => of({ candidates: [] })),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => this.duplicates.set(response.candidates ?? []));
  }

  protected toggleMoreActions(): void {
    this.moreActionsOpen.update((open) => !open);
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

  protected deleteContact(): void {
    this.contacts
      .delete(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.toasts.success('Contato excluído', 'O contato foi removido do CRM.');
        void this.router.navigate(['/app/contacts']);
      });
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
}
