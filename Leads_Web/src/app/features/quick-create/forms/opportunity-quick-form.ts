import { Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { catchError, finalize, of } from 'rxjs';

import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { MoneyInput } from '@shared/ui/money-input/money-input';

import { CompanySelect } from '@features/companies/components/company-select/company-select';
import {
  createOpportunityForm,
  toOpportunityRequest,
} from '@features/opportunities/forms/opportunity-form';
import { OpportunityStageSelect } from '@features/opportunities/components/opportunity-stage-select/opportunity-stage-select';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';

import type { QuickCreateContext } from '../quick-create.service';
import type { QuickCreated } from './quick-created';

/**
 * Oportunidade no mínimo que a API exige: título, empresa e etapa.
 *
 * Valor esperado entra porque é a primeira pergunta que alguém faz sobre um negócio novo, e
 * porque sem ele o funil nasce sem previsão. Contato, categoria, recorrência, probabilidade e
 * data de fechamento continuam na página completa — a Issue diz que o editor completo é para
 * quando termos e stakeholders exigirem, e é exatamente aí que eles aparecem.
 */
@Component({
  selector: 'app-opportunity-quick-form',
  imports: [
    CompanySelect,
    FormErrorSummary,
    MoneyInput,
    OpportunityStageSelect,
    ReactiveFormsModule,
    TextField,
  ],
  templateUrl: './opportunity-quick-form.html',
})
export class OpportunityQuickForm {
  private readonly opportunities = inject(OpportunitiesService);
  private readonly errorMapper = inject(FormErrorMapper);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly context = input<QuickCreateContext>({});
  readonly created = output<QuickCreated>();

  protected readonly form = createOpportunityForm();
  protected readonly saving = signal(false);
  protected readonly formErrors = signal<readonly string[]>([]);

  constructor() {
    // `effect`, e não uma leitura no construtor: uma entrada de sinal ainda vale o padrão
    // quando o construtor roda.
    effect(() => {
      const context = this.context();
      if (context.companyId) {
        this.form.controls.companyId.setValue(context.companyId, { emitEvent: false });
      }
      if (context.contactId) {
        this.form.controls.primaryContactId.setValue(context.contactId, { emitEvent: false });
      }
    });
  }

  protected get companyIsFixed(): boolean {
    return Boolean(this.context().companyId);
  }

  protected get companyName(): string {
    return this.context().companyName ?? 'a empresa desta tela';
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(['Informe o título, a empresa e a etapa do funil.']);
      return;
    }

    this.saving.set(true);
    this.formErrors.set([]);

    this.opportunities
      .create(toOpportunityRequest(this.form.getRawValue()))
      .pipe(
        catchError((error: unknown) => {
          const general = this.errorMapper.applyApiError(this.form, error);
          this.formErrors.set([general || 'Revise os campos destacados.']);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((opportunity) => {
        if (!opportunity?.id) return;
        this.toasts.success('Oportunidade criada', opportunity.title ?? 'Cadastro concluído.');
        this.created.emit({
          label: opportunity.title ?? 'Oportunidade',
          url: `/app/opportunities/${opportunity.id}`,
        });
      });
  }
}
