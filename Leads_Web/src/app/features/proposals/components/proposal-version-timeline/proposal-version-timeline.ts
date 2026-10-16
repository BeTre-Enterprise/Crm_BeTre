import { Component, computed, Input, input } from '@angular/core';
import { RouterLink } from '@angular/router';

import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { ProposalStatusBadge } from '../proposal-status-badge/proposal-status-badge';
import type { ProposalStatus, ProposalVersionSummaryDto } from '../../models/proposals.models';

/** O passo que a versão representa, já legível. */
interface VersionStep {
  readonly id: string;
  readonly version: number;
  readonly status: ProposalStatus;
  readonly finalPrice: number;
  readonly currency: string;
  readonly happenedAt: string | null;
  readonly headline: string;
  readonly detail: string | null;
  readonly derivedFrom: number | null;
  readonly isCurrent: boolean;
}

/**
 * A negociação como sequência de versões.
 *
 * A tela anterior destacava arquivos — `proposta-comercial-v1-download-...pdf` — e entender o
 * que tinha acontecido exigia ler nomes de arquivo em ordem. O que a pessoa precisa saber é
 * outro: v1 criada, enviada, recusada; v2 aberta a partir dela, enviada, aceita.
 *
 * Cada passo diz **o que aconteceu** e **quando**, com o valor ao lado. O download do PDF não
 * é um passo da negociação: ele mora nos anexos, e a Issue Leads_API#65 já o desligou da
 * timeline comercial.
 */
@Component({
  selector: 'app-proposal-version-timeline',
  imports: [DateValuePipe, MoneyPipe, ProposalStatusBadge, RouterLink],
  templateUrl: './proposal-version-timeline.html',
  styleUrl: './proposal-version-timeline.scss',
})
export class ProposalVersionTimeline {
  readonly versions = input<readonly ProposalVersionSummaryDto[]>([]);
  @Input() currentId = '';

  protected readonly steps = computed<readonly VersionStep[]>(() =>
    this.versions()
      .slice()
      .sort((first, second) => (first.version ?? 0) - (second.version ?? 0))
      .map((version) => this.toStep(version)),
  );

  private toStep(version: ProposalVersionSummaryDto): VersionStep {
    // `effectiveStatus` é o que vale hoje; `status` é o que está gravado. Uma proposta cuja
    // validade passou continua `Sent` na coluna, e mostrar isso diria "aguardando resposta"
    // sobre um documento que já não vale.
    const status = (version.effectiveStatus ?? version.status ?? 'Draft') as ProposalStatus;

    const { headline, detail, happenedAt } = this.describe(version, status);

    return {
      id: version.id ?? '',
      version: version.version ?? 0,
      status,
      finalPrice: version.finalPrice ?? 0,
      currency: version.currency || 'BRL',
      happenedAt,
      headline,
      detail,
      derivedFrom: this.derivedFromVersion(version),
      isCurrent: version.id === this.currentId,
    };
  }

  private describe(
    version: ProposalVersionSummaryDto,
    status: ProposalStatus,
  ): { headline: string; detail: string | null; happenedAt: string | null } {
    switch (status) {
      case 'Accepted':
        return {
          headline: 'Aceita pelo cliente',
          detail: null,
          happenedAt: version.acceptedAt ?? null,
        };
      case 'Rejected':
        return {
          headline: 'Recusada pelo cliente',
          detail: version.rejectedReason ?? null,
          happenedAt: version.rejectedAt ?? null,
        };
      case 'Cancelled':
        return {
          headline: 'Retirada pela empresa',
          detail: version.cancelReason ?? null,
          happenedAt: version.cancelledAt ?? null,
        };
      case 'Expired':
        return {
          headline: 'Validade vencida sem resposta',
          detail: null,
          happenedAt: version.validUntil ?? null,
        };
      case 'Sent':
        return {
          headline: 'Enviada, aguardando resposta',
          detail: version.validUntil ? null : 'Sem data de validade.',
          happenedAt: version.sentAt ?? null,
        };
      default:
        return {
          headline: 'Em rascunho',
          detail: version.revisionReason ?? null,
          happenedAt: version.createdAt ?? null,
        };
    }
  }

  /** De qual versão esta nasceu. Sem a linhagem, três versões são três propostas soltas. */
  private derivedFromVersion(version: ProposalVersionSummaryDto): number | null {
    if (!version.derivedFromProposalId) return null;

    return (
      this.versions().find((candidate) => candidate.id === version.derivedFromProposalId)
        ?.version ?? null
    );
  }
}
