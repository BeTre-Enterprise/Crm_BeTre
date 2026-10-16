import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of, switchMap } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { MoneyValue } from '@shared/ui/value/money-value';

import { RateCardStatusBadge } from '../../components/rate-card-status-badge/rate-card-status-badge';
import { rateCardStatus, type RateCardRateDto } from '../../models/rate-card.models';
import { RateCardService } from '../../services/rate-card.service';

/**
 * Uma faixa de preço/hora, com as ações que a vigência dela permite.
 *
 * A faixa não é um cadastro: é um trecho de história. A linha da estimativa guarda o valor
 * aplicado, mas não guarda de onde ele veio — quem pergunta "por que esta hora custou 180" só
 * encontra a resposta aqui.
 *
 * Por isso as ações mudam conforme o período. A faixa que ainda não começou é um reajuste
 * agendado e pode ser corrigida ou apagada; a que já valeu tem valor, moeda, papel e início
 * congelados, e a saída dela é encerrar a vigência. Antes a tela oferecia "Excluir" para
 * qualquer faixa e deixava a API recusar — o botão prometia uma coisa que só falhava depois
 * do clique.
 */
@Component({
  selector: 'app-rate-card-detail-page',
  imports: [
    ActionButton,
    ConfirmDialog,
    DateTimePipe,
    DateValuePipe,
    MoneyValue,
    PageHeader,
    RateCardStatusBadge,
    RouterLink,
  ],
  templateUrl: './rate-card-detail.html',
  styleUrl: './rate-card-detail.scss',
})
export class RateCardDetailPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly rateCard = inject(RateCardService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);
  protected readonly status = rateCardStatus;

  protected readonly rate = signal<RateCardRateDto | null>(null);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly deleteOpen = signal(false);
  protected readonly closeOpen = signal(false);
  protected readonly working = signal(false);

  /** Ainda não começou: nada foi cobrado com ela, e tudo continua editável. */
  protected readonly isScheduled = computed(() => {
    const rate = this.rate();
    return rate !== null && rateCardStatus(rate) === 'future';
  });

  /** Já valeu e ainda vale: é a que responde pelo preço de hoje. */
  protected readonly isCurrent = computed(() => {
    const rate = this.rate();
    return rate !== null && rateCardStatus(rate) === 'current';
  });

  /** A frase que explica o estado, em vez de um rótulo fixo que mente em dois dos três casos. */
  protected readonly periodSummary = computed(() => {
    const rate = this.rate();
    if (!rate) return '';

    switch (rateCardStatus(rate)) {
      case 'future':
        return 'Reajuste agendado: ainda não é aplicado a nenhuma composição.';
      case 'expired':
        return 'Período encerrado: explica o preço das estimativas montadas enquanto valia.';
      default:
        return rate.validTo
          ? 'Vigente: é o valor aplicado hoje, até o fim do período.'
          : 'Vigente: é o valor aplicado hoje, sem data de término.';
    }
  });

  constructor() {
    this.route.paramMap
      .pipe(
        switchMap((params) => {
          this.loading.set(true);
          this.errorMessage.set('');
          return this.rateCard.getRate(params.get('id') ?? '').pipe(
            catchError(() => {
              this.errorMessage.set('Não foi possível carregar o preço solicitado.');
              return of(null);
            }),
            finalize(() => this.loading.set(false)),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((rate) => this.rate.set(rate));
  }

  /** Encerrar hoje: `validTo` nulo significa "para de valer agora" na API. */
  protected closeValidity(): void {
    const rate = this.rate();
    if (!rate) return;

    this.working.set(true);
    this.rateCard
      .closeRate(rate.id, { validTo: null })
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível encerrar', this.explainFailure(error));
          return of(null);
        }),
        finalize(() => {
          this.working.set(false);
          this.closeOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.rate.set(updated);
        this.toasts.success(
          'Vigência encerrada',
          'Cadastre a faixa nova com o valor novo; esta continua explicando o passado.',
        );
      });
  }

  protected deleteRate(): void {
    const rate = this.rate();
    if (!rate) return;

    this.working.set(true);
    this.rateCard
      .deleteRate(rate.id)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível excluir', this.explainFailure(error));
          return of('failed' as const);
        }),
        finalize(() => {
          this.working.set(false);
          this.deleteOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (result === 'failed') return;
        this.toasts.success('Reajuste removido', 'Ele nunca chegou a ser aplicado.');
        void this.router.navigate(['/app/rate-card']);
      });
  }

  /** A recusa da API já vem explicada; repassá-la diz o que fazer em vez de só negar. */
  private explainFailure(error: unknown): string {
    if (error instanceof HttpErrorResponse && (error.status === 400 || error.status === 409)) {
      const message = (error.error as { message?: string } | null)?.message;
      if (message) return message;
    }

    return 'Recarregue a página e tente novamente.';
  }
}
