import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { ContactsService } from '@features/contacts/services/contacts.service';
import { OpportunityStatusBadge } from '@features/opportunities/components/opportunity-status-badge/opportunity-status-badge';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import type { OpportunityDto } from '@features/opportunities/models/opportunities.models';
import { EntityAttachmentsPanel } from '@shared/entity-context/components/entity-attachments-panel/entity-attachments-panel';
import { EntityNotesPanel } from '@shared/entity-context/components/entity-notes-panel/entity-notes-panel';
import { EntityTimelinePanel } from '@shared/entity-context/components/entity-timeline-panel/entity-timeline-panel';
import type { EntityContext } from '@shared/entity-context/models/entity-context.model';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { RichContent } from '@shared/ui/rich-content/rich-content';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { AcceptProposalDialog } from '../../components/accept-proposal-dialog/accept-proposal-dialog';
import { ProposalPricingSummary } from '../../components/proposal-pricing-summary/proposal-pricing-summary';
import {
  RejectProposalDialog,
  ProposalRejectDialogResult,
} from '../../components/reject-proposal-dialog/reject-proposal-dialog';
import { SendProposalDialog } from '../../components/send-proposal-dialog/send-proposal-dialog';
import { ProposalReasonDialog } from '../../components/proposal-reason-dialog/proposal-reason-dialog';
import { ProposalVersionTimeline } from '../../components/proposal-version-timeline/proposal-version-timeline';
import {
  proposalCode,
  type CommercialAgreementDto,
  type ProposalDetailsDto,
  type ProposalHardDeleteRefusalDto,
  type ProposalSendRequest,
  type ProposalStatus,
  type ProposalVersionSummaryDto,
} from '../../models/proposals.models';
import { ProposalsService } from '../../services/proposals.service';
import { ProposalStatusBadge } from '../../components/proposal-status-badge/proposal-status-badge';

@Component({
  selector: 'app-proposal-detail-page',
  imports: [
    ProposalStatusBadge,
    AcceptProposalDialog,
    DateValuePipe,
    EntityAttachmentsPanel,
    EntityNotesPanel,
    EntityTimelinePanel,
    ErrorState,
    LoadingState,
    MoneyPipe,
    OpportunityStatusBadge,
    OwnerAvatar,
    PageHeader,
    ProposalPricingSummary,
    RichContent,
    RejectProposalDialog,
    ProposalReasonDialog,
    ProposalVersionTimeline,
    RouterLink,
    SendProposalDialog,
  ],
  templateUrl: './proposal-detail.html',
  styleUrl: './proposal-detail.scss',
})
export class ProposalDetailPage {
  private readonly proposals = inject(ProposalsService);
  private readonly opportunities = inject(OpportunitiesService);
  private readonly contacts = inject(ContactsService);
  private readonly users = inject(UsersLookupService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly loading = signal(true);
  protected readonly actionLoading = signal(false);
  protected readonly documentLoading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly proposal = signal<ProposalDetailsDto | null>(null);
  protected readonly opportunity = signal<OpportunityDto | null>(null);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);
  protected readonly recipientEmails = signal<readonly string[]>([]);
  protected readonly sendOpen = signal(false);
  protected readonly acceptOpen = signal(false);
  protected readonly rejectOpen = signal(false);
  protected readonly revisionOpen = signal(false);
  protected readonly cancelOpen = signal(false);
  protected readonly removeOpen = signal(false);
  protected readonly hardDeleteOpen = signal(false);
  protected readonly adminOpen = signal(false);
  protected readonly versions = signal<readonly ProposalVersionSummaryDto[]>([]);
  protected readonly agreement = signal<CommercialAgreementDto | null>(null);
  protected readonly deleteBlockers = signal<readonly string[]>([]);
  protected readonly deleteAlternative = signal('');
  protected readonly context = computed<EntityContext>(() => ({
    entityType: 'Proposal',
    entityId: this.id,
    label: `Proposta v${this.proposal()?.version ?? ''}`.trim(),
  }));

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));
    this.load();
  }

  protected canEdit(proposal: ProposalDetailsDto): boolean {
    return this.auth.can('proposals.write') && proposal.status === 'Draft';
  }

  protected canSend(proposal: ProposalDetailsDto): boolean {
    return this.auth.can('proposals.send') && proposal.status === 'Draft';
  }

  // Aceitar e recusar sao decisao sobre a proposta, nao edicao: quem escreve rascunho nao
  // necessariamente decide o desfecho, e o backend separa as duas em `proposals.decide`.
  protected canClose(proposal: ProposalDetailsDto): boolean {
    return this.auth.can('proposals.decide') && proposal.status === 'Sent';
  }

  /**
   * O status que vale hoje.
   *
   * `status` é o que está gravado; uma proposta cuja validade passou continua `Sent` na coluna,
   * porque vencer não é um comando — não há quem o dispare. A API deriva e devolve
   * `effectiveStatus`, e é ele que a tela mostra.
   */
  protected effectiveStatus(proposal: ProposalDetailsDto): ProposalStatus {
    return (proposal.effectiveStatus ?? proposal.status ?? 'Draft') as ProposalStatus;
  }

  /**
   * Abrir a versão seguinte substitui o antigo "retornar a rascunho".
   *
   * Só uma versão já apresentada ao cliente origina outra: o rascunho continua editável, e
   * oferecer "nova versão" nele seria oferecer o que ele já é.
   */
  protected canCreateRevision(proposal: ProposalDetailsDto): boolean {
    const status = this.effectiveStatus(proposal);
    return (
      this.auth.can('proposals.write') &&
      (status === 'Sent' || status === 'Rejected' || status === 'Expired' || status === 'Cancelled')
    );
  }

  /** A empresa retira a proposta. Aceita ou recusada não se cancela: a resposta já existe. */
  protected canCancel(proposal: ProposalDetailsDto): boolean {
    const status = this.effectiveStatus(proposal);
    return (
      this.auth.can('proposals.decide') &&
      (status === 'Draft' || status === 'Sent' || status === 'Expired')
    );
  }

  protected canAdminister(): boolean {
    return this.auth.can('proposals.delete');
  }

  protected downloadDocument(proposal: ProposalDetailsDto): void {
    this.documentLoading.set(true);
    this.proposals
      .downloadDocument(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível baixar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => this.documentLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((blob) => {
        if (!blob) return;

        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `proposta-v${proposal.version}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      });
  }

  protected send(request: ProposalSendRequest = { sendEmail: false, recipients: [] }): void {
    this.actionLoading.set(true);
    this.proposals
      .send(this.id, request)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível enviar', 'Revise a situação da proposta.');
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.sendOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (proposal) {
          this.proposal.set(proposal);
          this.toasts.success('Proposta enviada', 'Agora ela aguarda retorno do cliente.');
        }
      });
  }

  protected createRevision(reason: string): void {
    this.actionLoading.set(true);
    this.proposals
      .createRevision(this.id, reason)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível abrir a versão', this.apiMessage(error));
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.revisionOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((revision) => {
        if (!revision?.id) return;
        this.toasts.success(
          `Versão v${revision.version} aberta`,
          'A anterior fica intacta, com o status que alcançou.',
        );
        void this.router.navigate(['/app/proposals', revision.id]);
      });
  }

  protected cancel(reason: string): void {
    this.actionLoading.set(true);
    this.proposals
      .cancel(this.id, reason)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível cancelar', this.apiMessage(error));
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.cancelOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (!proposal) return;
        this.proposal.set(proposal);
        this.loadVersions(proposal.opportunityId ?? '');
        this.toasts.success(
          'Proposta retirada',
          'Ela sai da espera sem virar recusa do cliente. A rodada seguinte continua possível.',
        );
      });
  }

  protected remove(reason: string): void {
    this.actionLoading.set(true);
    this.proposals
      .remove(this.id, reason)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível remover', this.apiMessage(error));
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.removeOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (!proposal) return;
        this.proposal.set(proposal);
        this.toasts.success(
          'Fora das listas',
          'Nada saiu da tabela: o histórico, os documentos e a auditoria continuam onde estavam.',
        );
      });
  }

  protected restore(): void {
    this.actionLoading.set(true);
    this.proposals
      .restore(this.id)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível restaurar', this.apiMessage(error));
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (!proposal) return;
        this.proposal.set(proposal);
        this.toasts.success('De volta às listas', 'A proposta voltou à operação do dia.');
      });
  }

  /**
   * Apaga da tabela — só o rascunho que nunca participou de nada.
   *
   * Quando a API recusa, ela devolve **a lista de motivos**, e a tela mostra essa lista no
   * próprio diálogo: "não pode" sem "por quê" faz quem opera tentar de novo pela lateral.
   */
  protected hardDelete(reason: string): void {
    this.actionLoading.set(true);
    this.deleteBlockers.set([]);
    this.proposals
      .hardDelete(this.id, reason)
      .pipe(
        catchError((error: unknown) => {
          const refusal = this.refusal(error);
          if (refusal?.blockers?.length) {
            this.deleteBlockers.set(refusal.blockers);
            this.deleteAlternative.set(refusal.alternative ?? '');
          } else {
            this.toasts.error('Não foi possível excluir', this.apiMessage(error));
            this.hardDeleteOpen.set(false);
          }
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((removed) => {
        if (removed === null) return;
        this.hardDeleteOpen.set(false);
        this.toasts.success('Rascunho excluído', 'A linha saiu da tabela.');
        void this.router.navigate(['/app/proposals']);
      });
  }

  private apiMessage(error: unknown): string {
    const message = (error as { error?: { message?: string } })?.error?.message;
    return message || 'Revise a situação da proposta.';
  }

  private refusal(error: unknown): ProposalHardDeleteRefusalDto | null {
    return (error as { error?: ProposalHardDeleteRefusalDto })?.error ?? null;
  }

  protected accept(): void {
    this.actionLoading.set(true);
    this.proposals
      .accept(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error(
            'Não foi possível aceitar',
            'A proposta precisa estar enviada e a oportunidade aberta.',
          );
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.acceptOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (proposal) {
          this.proposal.set(proposal);
          this.toasts.success('Proposta aceita', 'A oportunidade foi marcada como ganha.');
          this.loadOpportunity(proposal.opportunityId ?? '');
          this.loadVersions(proposal.opportunityId ?? '');
          this.loadAgreement(proposal);
        }
      });
  }

  protected reject(event: ProposalRejectDialogResult): void {
    this.actionLoading.set(true);
    this.proposals
      .reject(this.id, event)
      .pipe(
        catchError(() => {
          this.toasts.error(
            'Não foi possível rejeitar',
            'Informe o motivo e revise a situação da proposta.',
          );
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.rejectOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (proposal) {
          this.proposal.set(proposal);
          this.toasts.success(
            'Proposta rejeitada',
            event.markOpportunityAsLost
              ? 'A oportunidade também foi marcada como perdida.'
              : 'A oportunidade segue aberta.',
          );
          this.loadOpportunity(proposal.opportunityId ?? '');
          this.loadVersions(proposal.opportunityId ?? '');
        }
      });
  }

  protected code(proposal: ProposalDetailsDto): string {
    return proposalCode(proposal);
  }

  protected ownerId(proposal: ProposalDetailsDto): string | null {
    return proposal.ownerUserId || this.opportunity()?.ownerUserId || null;
  }

  protected ownerLabel(proposal: ProposalDetailsDto): string {
    const ownerId = this.ownerId(proposal);
    if (!ownerId) return 'Sem responsável';
    return this.ownerOption(ownerId)?.label ?? 'Responsável não encontrado';
  }

  protected ownerEmail(proposal: ProposalDetailsDto): string {
    return this.ownerOption(this.ownerId(proposal))?.email ?? '';
  }

  protected ownerRoles(proposal: ProposalDetailsDto): readonly string[] {
    return this.ownerOption(this.ownerId(proposal))?.roles ?? [];
  }

  private load(): void {
    this.loading.set(true);
    this.proposals
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a proposta.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        this.proposal.set(proposal);
        this.loadOpportunity(proposal?.opportunityId ?? '');
        this.loadVersions(proposal?.opportunityId ?? '');
        this.loadAgreement(proposal);
      });
  }

  /** A sequência da negociação. Sem ela, três versões são três propostas soltas. */
  private loadVersions(opportunityId: string): void {
    if (!opportunityId) return;
    this.proposals
      .versions(opportunityId)
      .pipe(
        catchError(() => of([] as readonly ProposalVersionSummaryDto[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((versions) => this.versions.set(versions));
  }

  /**
   * O acordo comercial da versão aceita.
   *
   * `404` é a resposta honesta para um aceite anterior à CRM062: o acordo congelado não
   * existe, e inventá-lo a partir do CRM de hoje seria pior — por isso o erro vira ausência,
   * e não uma mensagem de falha.
   */
  private loadAgreement(proposal: ProposalDetailsDto | null): void {
    if (!proposal?.opportunityId || proposal.status !== 'Accepted') {
      this.agreement.set(null);
      return;
    }

    this.proposals
      .agreement(proposal.opportunityId)
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((agreement) => this.agreement.set(agreement));
  }

  private loadOpportunity(id: string): void {
    if (!id) return;
    this.opportunities
      .getById(id)
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((opportunity) => {
        this.opportunity.set(opportunity);
        const contactId = opportunity?.primaryContactId;
        if (!contactId) {
          this.recipientEmails.set([]);
          return;
        }
        this.contacts
          .getById(contactId)
          .pipe(
            catchError(() => of(null)),
            takeUntilDestroyed(this.destroyRef),
          )
          .subscribe((contact) =>
            this.recipientEmails.set(
              [contact?.email, ...(contact?.additionalEmails ?? [])].filter(
                (email): email is string => Boolean(email),
              ),
            ),
          );
      });
  }

  private ownerOption(ownerId: string | null | undefined): OwnerOption | undefined {
    return ownerId ? this.ownerOptions().find((owner) => owner.id === ownerId) : undefined;
  }
}
