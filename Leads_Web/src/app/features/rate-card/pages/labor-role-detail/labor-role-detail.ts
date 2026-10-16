import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of, switchMap } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { LoadingState } from '@shared/ui/states/loading-state';

import { LaborRoleStatusBadge } from '../../components/labor-role-status-badge/labor-role-status-badge';
import type { LaborRoleDto } from '../../models/rate-card.models';
import { RateCardService } from '../../services/rate-card.service';

/**
 * O papel de trabalho, com as duas saídas que ele tem.
 *
 * Inativar e excluir não são a mesma ação com nomes diferentes, e a tela não pode
 * apresentá-las como se fossem: inativar tira o papel das composições novas e é reversível;
 * excluir só existe para o cadastro criado por engano e não tem volta. Por isso a primeira é
 * neutra e a segunda é a única em tom destrutivo — antes as duas dividiam o mesmo botão
 * vermelho, e a reversível parecia a perigosa.
 *
 * O papel inativo também era um beco sem saída: a API sabia reativar desde sempre, e a tela
 * não oferecia o caminho de volta.
 */
@Component({
  selector: 'app-labor-role-detail-page',
  imports: [
    ConfirmDialog,
    DateTimePipe,
    LaborRoleStatusBadge,
    LoadingState,
    PageHeader,
    RouterLink,
  ],
  templateUrl: './labor-role-detail.html',
  styleUrl: './labor-role-detail.scss',
})
export class LaborRoleDetailPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly rateCard = inject(RateCardService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly role = signal<LaborRoleDto | null>(null);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly deactivateOpen = signal(false);
  protected readonly activateOpen = signal(false);
  protected readonly deleteOpen = signal(false);
  protected readonly working = signal(false);

  /** O que a exclusão faz, em frases verificáveis. "Tem certeza?" não informa nada. */
  protected readonly deleteImpact = computed<readonly string[]>(() => [
    'O cadastro sai da tabela e não pode ser recuperado pela tela.',
    'Só passa se nenhuma estimativa e nenhuma faixa de preço/hora apontarem para ele.',
    'Para tirar de circulação sem apagar, use Inativar: as estimativas antigas continuam mostrando o papel.',
    'O motivo fica registrado na auditoria — depois da exclusão, é o que sobra para explicar.',
  ]);

  constructor() {
    this.route.paramMap
      .pipe(
        switchMap((params) => {
          this.loading.set(true);
          this.errorMessage.set('');
          return this.rateCard.getLaborRole(params.get('id') ?? '').pipe(
            catchError(() => {
              this.errorMessage.set('Não foi possível carregar o papel solicitado.');
              return of(null);
            }),
            finalize(() => this.loading.set(false)),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((role) => this.role.set(role));
  }

  protected deactivate(): void {
    const role = this.role();
    if (!role) return;

    this.working.set(true);
    this.rateCard
      .deactivateLaborRole(role.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível inativar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => {
          this.working.set(false);
          this.deactivateOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.role.set(updated);
        this.toasts.success(
          'Papel inativado',
          'Ele sai das composições novas; o histórico continua como está.',
        );
      });
  }

  protected activate(): void {
    const role = this.role();
    if (!role) return;

    this.working.set(true);
    this.rateCard
      .activateLaborRole(role.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível reativar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => {
          this.working.set(false);
          this.activateOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.role.set(updated);
        this.toasts.success('Papel reativado', 'Ele volta a ser oferecido em composições novas.');
      });
  }

  protected remove(reason: string): void {
    const role = this.role();
    if (!role) return;

    this.working.set(true);
    this.rateCard
      .deleteLaborRole(role.id, reason)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível excluir', this.explainDeleteFailure(error));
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
        this.toasts.success('Papel excluído', 'O cadastro nunca tinha sido usado.');
        this.goBack();
      });
  }

  /**
   * O conflito da API já vem com a dependência e a contagem. Repassá-lo é melhor do que
   * traduzir para "não foi possível excluir", que manda a pessoa adivinhar onde procurar.
   */
  private explainDeleteFailure(error: unknown): string {
    if (error instanceof HttpErrorResponse && error.status === 409) {
      const message = (error.error as { message?: string } | null)?.message;
      if (message) return message;
      return 'Este papel está em uso. Inative-o em vez de excluir.';
    }

    return 'Recarregue a página e tente novamente.';
  }

  protected goBack(): void {
    void this.router.navigate(['/app/labor-roles']);
  }
}
