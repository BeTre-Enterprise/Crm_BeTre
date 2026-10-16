import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { ServiceCatalogStatusBadge } from '../../components/service-catalog-status-badge/service-catalog-status-badge';
import type { ServiceCatalogItemDto } from '../../models/service-catalog.models';
import {
  serviceCatalogCategoryLabel,
  serviceCatalogUnitLabel,
} from '../../models/service-catalog.models';
import { ServiceCatalogService } from '../../services/service-catalog.service';

@Component({
  selector: 'app-service-catalog-detail-page',
  imports: [
    ConfirmDialog,
    DateTimePipe,
    ErrorState,
    LoadingState,
    PageHeader,
    RouterLink,
    ServiceCatalogStatusBadge,
  ],
  templateUrl: './service-catalog-detail.html',
  styleUrl: './service-catalog-detail.scss',
})
export class ServiceCatalogDetailPage {
  private readonly serviceCatalog = inject(ServiceCatalogService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly loading = signal(true);
  protected readonly actionLoading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly item = signal<ServiceCatalogItemDto | null>(null);
  protected readonly deactivateOpen = signal(false);
  protected readonly activateOpen = signal(false);
  protected readonly deleteOpen = signal(false);

  /** O que a exclusao faz, em frases verificaveis. "Tem certeza?" nao informa nada. */
  protected readonly deleteImpact = computed<readonly string[]>(() => [
    'O item sai da tabela e nao pode ser recuperado pela tela.',
    'So passa se nenhuma proposta citar o item — inclusive as apagadas, porque uma proposta restaurada precisa voltar resolvendo o que cita.',
    'Para tirar de circulacao sem apagar, use Desativar: a proposta que ja citava o item nao muda.',
    'O motivo fica registrado na auditoria — depois da exclusao, e o que sobra para explicar.',
  ]);

  protected readonly categoryLabel = serviceCatalogCategoryLabel;
  protected readonly unitLabel = serviceCatalogUnitLabel;

  constructor() {
    this.load();
  }

  protected remove(reason: string): void {
    this.actionLoading.set(true);
    this.serviceCatalog
      .remove(this.id, reason)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Nao foi possivel excluir', this.explainDeleteFailure(error));
          return of('failed' as const);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.deleteOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (result === 'failed') return;
        this.toasts.success('Servico excluido', 'O item nunca tinha sido usado.');
        void this.router.navigate(['/app/service-catalog']);
      });
  }

  /**
   * O conflito da API ja vem com a dependencia e a contagem. Repassa-lo e melhor do que
   * traduzir para "nao foi possivel excluir", que manda a pessoa adivinhar onde procurar.
   */
  private explainDeleteFailure(error: unknown): string {
    if (error instanceof HttpErrorResponse && error.status === 409) {
      const message = (error.error as { message?: string } | null)?.message;
      if (message) return message;
      return 'Este item esta em uso por propostas. Desative-o em vez de excluir.';
    }

    return 'Recarregue a pagina e tente novamente.';
  }

  protected tags(item: ServiceCatalogItemDto): readonly string[] {
    return (item.tags ?? '')
      .split(',')
      .map((tag) => tag.trim())
      .filter(Boolean);
  }

  protected deactivate(): void {
    this.actionLoading.set(true);
    this.serviceCatalog
      .deactivate(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível desativar', 'Revise permissões e tente novamente.');
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.deactivateOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((item) => {
        if (item) {
          this.item.set(item);
          this.toasts.success('Serviço desativado', 'O serviço não aparecerá como ativo.');
        }
      });
  }

  protected activate(): void {
    this.actionLoading.set(true);
    this.serviceCatalog
      .activate(this.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível reativar', 'Revise permissões e tente novamente.');
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.activateOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((item) => {
        if (item) {
          this.item.set(item);
          this.toasts.success('Serviço reativado', 'O serviço voltou a ficar disponível.');
        }
      });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.serviceCatalog
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o serviço do catálogo.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((item) => this.item.set(item));
  }
}
