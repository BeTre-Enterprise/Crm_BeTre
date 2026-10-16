import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { RichContent } from '@shared/ui/rich-content/rich-content';

import type {
  PublicProposalDecisionResultDto,
  PublicProposalDto,
  PublicProposalItemDto,
} from '@core/api/generated/models';
import { PublicProposalService } from '../../services/public-proposal.service';

/** O que a página está mostrando agora. */
type PageState = 'loading' | 'unavailable' | 'proposal' | 'decided';

@Component({
  selector: 'app-public-proposal-page',
  imports: [DateValuePipe, FormsModule, MoneyPipe, RichContent, TextField, TextareaField],
  templateUrl: './public-proposal.html',
  styleUrl: './public-proposal.scss',
})
export class PublicProposalPage {
  private readonly service = inject(PublicProposalService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  private readonly token = this.route.snapshot.paramMap.get('token') ?? '';

  protected readonly state = signal<PageState>('loading');
  protected readonly proposal = signal<PublicProposalDto | null>(null);
  protected readonly decision = signal<PublicProposalDecisionResultDto | null>(null);
  protected readonly submitting = signal(false);
  protected readonly formError = signal('');

  protected readonly name = signal('');
  protected readonly email = signal('');
  protected readonly comment = signal('');
  protected readonly rejecting = signal(false);

  protected readonly currency = computed(() => this.proposal()?.currency || 'BRL');

  /**
   * Só oferece o botão quando a API diria sim.
   *
   * `canDecide` é derivado lá: vencida ou já respondida não decide. Mostrar o botão para
   * deixar a recusa acontecer depois do clique é prometer o que não se cumpre — e aqui quem
   * clica é o cliente, não alguém que conhece o sistema.
   */
  protected readonly canDecide = computed(() => this.proposal()?.canDecide === true);

  constructor() {
    this.load();
  }

  protected startAccept(): void {
    this.rejecting.set(false);
    this.submit('accept');
  }

  protected startReject(): void {
    this.rejecting.set(true);
    this.submit('reject');
  }

  /**
   * Envia a decisão.
   *
   * O botão trava enquanto a requisição está no ar: sem isso, o duplo clique manda dois
   * comandos. A API já é idempotente — a segunda resposta é a primeira decisão —, mas o
   * usuário não deveria depender disso para não ver duas coisas acontecerem.
   */
  private submit(action: 'accept' | 'reject'): void {
    // Duas travas, e as duas são necessárias: `submitting` impede o duplo clique enquanto a
    // requisição está no ar, e a decisão já registrada impede o reenvio depois dela. A API é
    // idempotente, mas o usuário não deveria depender disso para não ver duas coisas
    // acontecerem — e o componente não deveria depender do template ter escondido o botão.
    if (this.submitting() || this.decision()) return;

    const name = this.name().trim();
    const email = this.email().trim();
    const comment = this.comment().trim();

    if (!name || !email) {
      this.formError.set('Informe seu nome e e-mail para registrar a decisão.');
      return;
    }

    if (action === 'reject' && !comment) {
      this.formError.set('Conte o motivo da recusa: é o que orienta a próxima conversa.');
      return;
    }

    this.formError.set('');
    this.submitting.set(true);

    const request$ =
      action === 'accept'
        ? this.service.accept(this.token, { name, email, comment: comment || null })
        : this.service.reject(this.token, { name, email, comment });

    request$
      .pipe(
        catchError((error: unknown) => {
          this.formError.set(this.messageFor(error));
          return of(null);
        }),
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (!result) return;
        this.decision.set(result);
        this.state.set('decided');
      });
  }

  /** O item, como o cliente o lê: "Mensal, por prazo indeterminado" e não `Recurring`. */
  protected chargeLabel(item: PublicProposalItemDto): string {
    if (item.nature === 'NonFinancial') return 'Sem cobrança';
    if (item.nature !== 'Recurring') return 'Única';

    const cadence = this.frequencyLabel(item.recurrenceFrequency, item.recurrenceInterval);
    if (item.isIndefinite) return `${cadence}, por prazo indeterminado`;
    if (item.recurrenceCycleCount) return `${cadence}, por ${item.recurrenceCycleCount} ciclo(s)`;
    return cadence;
  }

  protected isNonFinancial(item: PublicProposalItemDto): boolean {
    return item.nature === 'NonFinancial';
  }

  protected hasRecurring(): boolean {
    return (this.proposal()?.items ?? []).some((item) => item.nature === 'Recurring');
  }

  protected hasNonFinancial(): boolean {
    return (this.proposal()?.items ?? []).some((item) => item.nature === 'NonFinancial');
  }

  protected considerationLabel(item: PublicProposalItemDto): string {
    switch (item.consideration) {
      case 'Case':
        return 'case de sucesso';
      case 'Testimonial':
        return 'depoimento';
      case 'Referral':
        return 'indicação';
      case 'Partnership':
        return 'parceria';
      case 'MarketAccess':
        return 'acesso a mercado';
      case 'Validation':
        return 'validação';
      default:
        return 'contrapartida acordada';
    }
  }

  /**
   * Por que a proposta não aceita mais resposta.
   *
   * A página distingue vencida de já respondida porque as duas pedem coisas diferentes de
   * quem está lendo — mas nunca distingue **link inválido** de **link revogado**: a API
   * responde igual aos dois de propósito, e a tela não inventa a diferença.
   */
  protected readonly closedReason = computed(() => {
    const proposal = this.proposal();
    if (!proposal || proposal.canDecide) return '';

    if (proposal.isExpired) {
      return 'A validade desta proposta venceu. Fale com quem a enviou para receber uma versão atualizada.';
    }

    if (proposal.status === 'Accepted') return 'Esta proposta já foi aceita. Obrigado!';
    if (proposal.status === 'Rejected') return 'Esta proposta já foi respondida.';
    if (proposal.status === 'Cancelled') return 'Esta proposta foi retirada por quem a enviou.';
    return 'Esta proposta não está aberta para resposta.';
  });

  private load(): void {
    if (!this.token) {
      this.state.set('unavailable');
      return;
    }

    this.service
      .view(this.token)
      .pipe(
        catchError(() => {
          this.state.set('unavailable');
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((proposal) => {
        if (!proposal) return;
        this.proposal.set(proposal);
        this.state.set('proposal');
      });
  }

  private frequencyLabel(
    frequency: string | null | undefined,
    interval: number | null | undefined,
  ): string {
    const every = interval && interval > 1 ? `a cada ${interval} ` : '';
    const plural = Boolean(interval && interval > 1);

    switch (frequency) {
      case 'Daily':
        return `${every}${plural ? 'dias' : 'Diária'}`;
      case 'Weekly':
        return `${every}${plural ? 'semanas' : 'Semanal'}`;
      case 'Monthly':
        return `${every}${plural ? 'meses' : 'Mensal'}`;
      case 'Quarterly':
        return `${every}${plural ? 'trimestres' : 'Trimestral'}`;
      case 'SemiAnnual':
        return `${every}${plural ? 'semestres' : 'Semestral'}`;
      case 'Annual':
        return `${every}${plural ? 'anos' : 'Anual'}`;
      default:
        return 'Recorrente';
    }
  }

  private messageFor(error: unknown): string {
    const status = (error as { status?: number })?.status;

    // A API responde `404` para token inválido, vencido e revogado — iguais de propósito. A
    // tela repete a indistinção em vez de adivinhar qual foi o caso.
    if (status === 404) return 'Este link não está mais disponível.';
    if (status === 429) return 'Muitas tentativas seguidas. Aguarde um instante e tente de novo.';

    const message = (error as { error?: { message?: string } })?.error?.message;
    return message || 'Não foi possível registrar sua resposta. Tente novamente em instantes.';
  }
}
