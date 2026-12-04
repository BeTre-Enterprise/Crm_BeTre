import { Component, DestroyRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type {
  DuplicateCandidateDto,
  LeadAdminDetails,
  LeadConversionResult,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import type { ReferenceCatalogItem } from '@features/admin-reference-catalogs/models/reference-catalog.models';
import { ReferenceCatalogsService } from '@features/admin-reference-catalogs/services/reference-catalogs.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { DuplicateCandidatesList } from '@shared/dedupe/components/duplicate-candidates-list/duplicate-candidates-list';
import { MergeWorkbench } from '@shared/dedupe/components/merge-workbench/merge-workbench';
import type { DedupeRecord } from '@shared/dedupe/models/dedupe.models';
import { DedupeMergeService } from '@shared/dedupe/services/dedupe-merge.service';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { EntityAttachmentsPanel } from '@shared/entity-context/components/entity-attachments-panel/entity-attachments-panel';
import { EntityNotesPanel } from '@shared/entity-context/components/entity-notes-panel/entity-notes-panel';
import { EntityTimelinePanel } from '@shared/entity-context/components/entity-timeline-panel/entity-timeline-panel';
import type { EntityContext } from '@shared/entity-context/models/entity-context.model';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import { ActivitiesService } from '@features/activities/services/activities.service';
import type { ActivityDto } from '@features/activities/models/activities.models';

import { LeadActions } from '../../components/lead-actions/lead-actions';
import { LeadPriorityBadge } from '../../components/lead-priority-badge/lead-priority-badge';
import { LeadScoreDetail } from '../../components/lead-score-detail/lead-score-detail';
import { LeadConversionWizard } from '../../components/lead-conversion-wizard/lead-conversion-wizard';
import { LeadStatusBadge } from '../../components/lead-status-badge/lead-status-badge';
import { LeadsService } from '../../services/leads.service';
import { ConcurrencyConflictService } from '@core/errors/concurrency-conflict.service';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';
import { InlineMessage } from '@shared/ui/feedback/inline-message/inline-message';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { LeadWhatsAppPanel } from '../../components/lead-whatsapp-panel/lead-whatsapp-panel';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';

@Component({
  selector: 'app-lead-detail-page',
  imports: [
    DateTimePipe,
    DuplicateCandidatesList,
    EntityAttachmentsPanel,
    EntityNotesPanel,
    EntityTimelinePanel,
    ErrorState,
    InlineMessage,
    LeadActions,
    LeadConversionWizard,
    LeadPriorityBadge,
    LeadScoreDetail,
    LeadStatusBadge,
    LeadWhatsAppPanel,
    LoadingState,
    MergeWorkbench,
    OverlayHost,
    OwnerSelect,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    TextareaField,
  ],
  templateUrl: './lead-detail.html',
  styleUrl: './lead-detail.scss',
})
export class LeadDetailPage {
  private readonly leads = inject(LeadsService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly concurrencyConflicts = inject(ConcurrencyConflictService);
  private readonly toasts = inject(ToastService);
  private readonly users = inject(UsersLookupService);
  private readonly dedupeMerge = inject(DedupeMergeService);
  protected readonly auth = inject(AuthService);
  private readonly referenceCatalogs = inject(ReferenceCatalogsService);
  private readonly activities = inject(ActivitiesService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly lead = signal<LeadAdminDetails | null>(null);
  protected readonly duplicates = signal<readonly DuplicateCandidateDto[]>([]);
  protected readonly duplicatesLoading = signal(false);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly showAssign = signal(false);
  protected readonly showDiscard = signal(false);
  protected readonly showWizard = signal(false);
  private readonly conversionWizard = viewChild(LeadConversionWizard);
  protected readonly mergeCandidate = signal<DedupeRecord | null>(null);
  private readonly mergeWorkbench = viewChild(MergeWorkbench);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);
  protected readonly nextActivity = signal<ActivityDto | null>(null);
  protected readonly entityContext = computed<EntityContext>(() => ({
    entityType: 'Lead',
    entityId: this.id,
    label: this.lead()?.name,
  }));
  protected readonly assignForm = new FormGroup({
    ownerUserId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });
  protected readonly discardReasons = signal<readonly ReferenceCatalogItem[]>([]);

  protected readonly discardReasonOptions = computed<readonly SelectOption[]>(() =>
    this.discardReasons().map((reason) => ({ value: reason.id, label: reason.name })),
  );

  protected readonly discardForm = new FormGroup({
    // O motivo classificado é o campo obrigatório; o texto livre virou detalhe opcional,
    // onde mora o que o catálogo ainda não previu.
    disqualificationReasonId: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    reason: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    // Conflito de edição concorrente recarrega apenas este registro, sem descartar
    // o restante do estado da tela (Leads_Web#1).
    this.concurrencyConflicts.registerReloader(() => this.reload(), this.destroyRef);
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));
    this.reload();

    // Só motivos ativos: um motivo inativado continua explicando os descartes antigos, mas
    // não deve ser oferecido em triagem nova.
    this.referenceCatalogs
      .list('lead-disqualification-reasons', true)
      .pipe(
        catchError(() => of([] as readonly ReferenceCatalogItem[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((reasons) => this.discardReasons.set(reasons));
  }

  protected reload(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.leads
      .getById(this.id, this.auth.can('leads.read-sensitive'))
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o lead.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((lead) => {
        this.lead.set(lead);
        if (lead?.ownerUserId) {
          this.assignForm.controls.ownerUserId.setValue(lead.ownerUserId);
        }
      });

    // Duplicados deixaram de depender de um clique. Ninguém aperta "Duplicados" num lead
    // que acha que é único — e é exatamente esse lead que precisa do aviso.
    this.loadDuplicates();
    this.loadNextActivity();
  }

  /**
   * O próximo compromisso em aberto.
   *
   * A timeline conta o que já aconteceu. A pergunta da triagem é outra: se alguém já
   * marcou o próximo passo. Um lead parado há duas semanas com reunião amanhã não precisa
   * de ninguém hoje; um parado há dois dias e sem nada agendado precisa.
   */
  private loadNextActivity(): void {
    this.activities
      .search({
        leadId: this.id,
        status: 'Open',
        sortBy: 'dueAt',
        sortDir: 'asc',
        page: 1,
        pageSize: 1,
      })
      .pipe(
        catchError(() => of({ items: [] })),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => this.nextActivity.set(page.items?.[0] ?? null));
  }

  /** Há quanto tempo o lead está esperando. Data absoluta não responde isso sem conta mental. */
  protected ageLabel(createdAt: string | null | undefined): string {
    if (!createdAt) return 'Sem data de entrada';

    const created = new Date(createdAt);
    if (Number.isNaN(created.getTime())) return 'Sem data de entrada';

    const today = new Date();
    const days = Math.floor(
      (new Date(today.getFullYear(), today.getMonth(), today.getDate()).getTime() -
        new Date(created.getFullYear(), created.getMonth(), created.getDate()).getTime()) /
        86_400_000,
    );

    if (days <= 0) return 'Entrou hoje';
    if (days === 1) return 'Entrou ontem';
    if (days < 30) return `Esperando há ${days} dias`;

    return `Esperando há ${Math.floor(days / 30)} mês(es)`;
  }

  protected loadDuplicates(): void {
    this.duplicatesLoading.set(true);
    this.leads
      .duplicates(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Duplicados', 'Não foi possível consultar duplicados.');
          return of({ candidates: [] });
        }),
        finalize(() => this.duplicatesLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => this.duplicates.set(response.candidates ?? []));
  }

  protected openAssign(): void {
    if (!this.assignForm.controls.ownerUserId.value && this.ownerOptions().length === 1) {
      this.assignForm.controls.ownerUserId.setValue(this.ownerOptions()[0].id);
    }

    this.showAssign.set(true);
  }

  protected assignOwner(): void {
    if (this.assignForm.invalid) {
      this.assignForm.markAllAsTouched();
      return;
    }

    this.leads
      .assignOwner(this.id, this.assignForm.controls.ownerUserId.value)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((lead) => {
        this.lead.set(lead);
        this.showAssign.set(false);
        this.toasts.success('Responsável atribuído', 'O lead foi atualizado.');
      });
  }

  protected markProcessed(): void {
    this.leads
      .markProcessed(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((lead) => {
        this.lead.set(lead);
        this.toasts.success('Lead processado', 'Status atualizado com sucesso.');
      });
  }

  protected discard(): void {
    if (this.discardForm.invalid) {
      this.discardForm.markAllAsTouched();
      return;
    }

    this.leads
      .discard(
        this.id,
        this.discardForm.controls.disqualificationReasonId.value,
        this.discardForm.controls.reason.value.trim() || null,
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((lead) => {
        this.lead.set(lead);
        this.showDiscard.set(false);
        this.toasts.success('Lead descartado', 'Motivo registrado.');
      });
  }

  /**
   * O assistente prepara o formulário com o que o lead já sabe antes de aparecer.
   *
   * Abrir vazio e preencher depois faz o primeiro passo piscar — e quem digita rápido
   * escreve por cima do que o sistema estava prestes a preencher.
   */
  protected openConversion(): void {
    this.conversionWizard()?.start(this.lead());
    this.showWizard.set(true);
  }

  /**
   * A conversão terminou; o assistente continua aberto mostrando os registros criados.
   *
   * Fechar sozinho aqui esconderia justamente os atalhos para o que acabou de nascer, e a
   * pessoa voltaria a procurá-los pela busca.
   */
  protected onConverted(result: LeadConversionResult): void {
    this.toasts.success(
      'Lead convertido',
      result.opportunityId
        ? 'Empresa, contato e oportunidade estão criados.'
        : 'Empresa e contato estão criados; nenhuma oportunidade foi aberta.',
    );
    this.reload();
  }

  /**
   * Abre a mesa de comparacao com o candidato escolhido.
   *
   * A sequencia de preview, escolha de campo, inversao e execucao mora na mesa, e nao aqui:
   * ela era a mesma nas tres telas de detalhe, escrita tres vezes. Merge nao tem desfazer,
   * e a tela que explica melhor nao pode depender de por onde a pessoa entrou.
   */
  protected requestMerge(candidate: DedupeRecord): void {
    this.mergeCandidate.set(candidate);
    this.mergeWorkbench()?.start(candidate);
  }

  protected onMerged(): void {
    this.mergeCandidate.set(null);
    this.loadDuplicates();
    this.reload();
  }

  protected ownerLabel(ownerId: string | null | undefined): string {
    if (!ownerId) {
      return 'Sem responsável';
    }

    return (
      this.ownerOptions().find((owner) => owner.id === ownerId)?.label ??
      'Responsável não encontrado'
    );
  }
}
