import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { ToastService } from '@core/services/toast.service';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { PricingTemplateForm } from '../../components/pricing-template-form/pricing-template-form';
import type {
  PricingTemplateDto,
  PricingTemplateUpsertRequest,
} from '../../models/pricing-templates.models';
import { PricingTemplatesService } from '../../services/pricing-templates.service';

@Component({
  selector: 'app-pricing-template-form-page',
  imports: [ErrorState, LoadingState, PageHeader, PricingTemplateForm],
  templateUrl: './pricing-template-form-page.html',
})
export class PricingTemplateFormPage {
  private readonly templates = inject(PricingTemplatesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly isEdit = this.id !== null;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly template = signal<PricingTemplateDto | null>(null);

  constructor() {
    if (!this.isEdit) return;

    this.templates
      .getById(this.id ?? '')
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

  protected save(body: PricingTemplateUpsertRequest): void {
    this.saving.set(true);
    this.formErrors.set([]);
    const request$ = this.isEdit
      ? this.templates.update(this.id ?? '', body)
      : this.templates.create(body);

    request$
      .pipe(
        catchError(() => {
          this.formErrors.set(['Não foi possível salvar o template de preço.']);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((template) => {
        if (template?.id) {
          this.toasts.success('Template salvo', 'Preset comercial atualizado.');
          void this.router.navigate(['/app/pricing-templates', template.id]);
        }
      });
  }

  protected cancel(): void {
    void this.router.navigate(
      this.isEdit ? ['/app/pricing-templates', this.id] : ['/app/pricing-templates'],
    );
  }
}
