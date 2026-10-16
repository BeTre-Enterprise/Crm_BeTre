import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { PricingTemplateStatusBadge } from '../../components/pricing-template-status-badge/pricing-template-status-badge';
import type { PricingTemplateDto } from '../../models/pricing-templates.models';
import { PricingTemplatesService } from '../../services/pricing-templates.service';

@Component({
  selector: 'app-pricing-template-detail-page',
  imports: [
    ConfirmDialog,
    DateTimePipe,
    ErrorState,
    LoadingState,
    MoneyPipe,
    PageHeader,
    PricingTemplateStatusBadge,
    RouterLink,
  ],
  templateUrl: './pricing-template-detail.html',
  styleUrl: './pricing-template-detail.scss',
})
export class PricingTemplateDetailPage {
  private readonly templates = inject(PricingTemplatesService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly loading = signal(true);
  protected readonly actionLoading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly template = signal<PricingTemplateDto | null>(null);
  protected readonly deactivateOpen = signal(false);

  constructor() {
    this.load();
  }

  protected percent(value: number | null | undefined): string {
    return `${Number(((value ?? 0) * 100).toFixed(2))}%`;
  }

  protected deactivate(): void {
    this.actionLoading.set(true);
    this.templates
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
      .subscribe((template) => {
        if (template) {
          this.template.set(template);
          this.toasts.success('Template desativado', 'O preset não aparecerá como ativo.');
        }
      });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.templates
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o template de preço.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((template) => this.template.set(template));
  }
}
