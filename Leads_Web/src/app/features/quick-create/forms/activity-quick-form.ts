import { Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { catchError, finalize, of } from 'rxjs';

import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { UserPreferencesService } from '@core/preferences/user-preferences.service';
import { ToastService } from '@core/services/toast.service';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

import { createActivityForm, toActivityRequest } from '@features/activities/forms/activity-form';
import { ACTIVITY_TYPE_OPTIONS } from '@features/activities/models/activities.models';
import { ActivitiesService } from '@features/activities/services/activities.service';

import type { QuickCreateContext } from '../quick-create.service';
import type { QuickCreated } from './quick-created';

/**
 * Atividade em quatro campos, já pendurada no que a tela de origem estava mostrando.
 *
 * O vínculo é a razão de a gaveta existir aqui: registrar "ligar amanhã" no meio de uma
 * oportunidade só ajuda se a ligação ficar **naquela** oportunidade. Criar solto e vincular
 * depois é o passo que ninguém dá.
 *
 * O fuso vem das preferências e a conversão é a mesma da página completa: o instante enviado
 * depende do relógio em que a pessoa marcou.
 */
@Component({
  selector: 'app-activity-quick-form',
  imports: [FormErrorSummary, ReactiveFormsModule, SelectField, TextField],
  templateUrl: './activity-quick-form.html',
})
export class ActivityQuickForm {
  private readonly activities = inject(ActivitiesService);
  private readonly preferences = inject(UserPreferencesService);
  private readonly errorMapper = inject(FormErrorMapper);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly context = input<QuickCreateContext>({});
  readonly created = output<QuickCreated>();

  protected readonly typeOptions: readonly SelectOption[] = ACTIVITY_TYPE_OPTIONS.map((option) => ({
    value: option.value,
    label: option.label,
  }));

  protected readonly form = createActivityForm();
  protected readonly saving = signal(false);
  protected readonly formErrors = signal<readonly string[]>([]);

  constructor() {
    // `effect`, e não uma leitura no construtor: uma entrada de sinal ainda vale o padrão
    // quando o construtor roda, e o vínculo — a razão de a gaveta existir aqui — nunca
    // chegava ao formulário.
    effect(() => {
      const context = this.context();
      this.form.controls.link.setValue(
        {
          leadId: '',
          companyId: context.companyId ?? '',
          contactId: context.contactId ?? '',
          opportunityId: context.opportunityId ?? '',
        },
        { emitEvent: false },
      );
    });
  }

  protected get linkedLabel(): string {
    const context = this.context();
    if (context.opportunityId) return 'este negócio';
    if (context.contactId) return 'este contato';
    if (context.companyId) return context.companyName ?? 'esta empresa';
    return '';
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(['Informe o assunto e a data de vencimento.']);
      return;
    }

    this.saving.set(true);
    this.formErrors.set([]);

    this.activities
      .create(toActivityRequest(this.form.getRawValue(), this.preferences.preferences().timeZone))
      .pipe(
        catchError((error: unknown) => {
          const general = this.errorMapper.applyApiError(this.form, error);
          this.formErrors.set([general || 'Revise os campos destacados.']);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((activity) => {
        if (!activity?.id) return;
        this.toasts.success('Atividade criada', activity.subject ?? 'Cadastro concluído.');
        this.created.emit({
          label: activity.subject ?? 'Atividade',
          url: `/app/activities/${activity.id}`,
        });
      });
  }
}
