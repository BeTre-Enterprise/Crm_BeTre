import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { UserPreferencesService } from '@core/preferences/user-preferences.service';
import { ToastService } from '@core/services/toast.service';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { EntityLinkPicker } from '../../components/entity-link-picker/entity-link-picker';
import type { ActivityDto, ActivityType, EntityLinkValue } from '../../models/activities.models';
import {
  ACTIVITY_PRIORITY_OPTIONS,
  ACTIVITY_RECURRENCE_OPTIONS,
  ACTIVITY_TYPE_OPTIONS,
  activityTypeRequiresContext,
} from '../../models/activities.models';
import { createActivityForm, emptyLinks, toActivityRequest } from '../../forms/activity-form';
import { ActivitiesService } from '../../services/activities.service';
import { utcToZonedInput } from '../../utils/activity-time-zone.utils';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { SelectField } from '@shared/ui/forms/select-field/select-field';
import { CheckboxField } from '@shared/ui/forms/checkbox-field/checkbox-field';

@Component({
  selector: 'app-activity-form-page',
  imports: [
    CheckboxField,
    EntityLinkPicker,
    ErrorState,
    FormErrorSummary,
    LoadingState,
    OwnerSelect,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    TextField,
    TextareaField,
  ],
  templateUrl: './activity-form.html',
  styleUrl: './activity-form.scss',
})
export class ActivityFormPage {
  private readonly activities = inject(ActivitiesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly errorMapper = inject(FormErrorMapper);
  private readonly auth = inject(AuthService);
  private readonly preferences = inject(UserPreferencesService);

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly isEdit = this.id !== null;
  protected readonly typeOptions = ACTIVITY_TYPE_OPTIONS;
  protected readonly priorityOptions = ACTIVITY_PRIORITY_OPTIONS;
  protected readonly recurrenceOptions = ACTIVITY_RECURRENCE_OPTIONS;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly initialLinks = signal<EntityLinkValue>(emptyLinks());

  protected readonly form = createActivityForm();

  /**
   * O tipo escolhido agora, como sinal.
   *
   * `toSignal` sobre `valueChanges` porque a detecção de mudanças é zoneless: ler
   * `form.value` direto no template não reagiria à troca do select.
   */
  private readonly formValue = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  /** Verdadeiro quando o tipo escolhido exige ao menos um vínculo. */
  protected readonly requiresContext = computed(() =>
    activityTypeRequiresContext(this.formValue()?.type as ActivityType | undefined),
  );

  protected readonly isRecurring = computed(
    () => (this.formValue()?.recurrence ?? 'None') !== 'None',
  );

  /** Dia inteiro: a hora gravada deixa de significar algo, então a tela para de pedi-la. */
  protected readonly isAllDay = computed(() => this.formValue()?.isAllDay === true);

  constructor() {
    if (!this.id) {
      const links = this.linkFromQuery();
      this.initialLinks.set(links);
      this.form.patchValue({
        ownerUserId: this.auth.can('users.read') ? '' : (this.auth.user()?.id ?? ''),
        dueAt: utcToZonedInput(
          this.route.snapshot.queryParamMap.get('scheduledAt'),
          this.timeZone(),
        ),
        link: links,
      });
      return;
    }

    this.activities
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a atividade.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((activity) => {
        if (activity) this.patchActivity(activity);
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(['Informe tipo, assunto e data agendada do follow-up.']);
      return;
    }

    const value = this.form.getRawValue();
    const hasContext = Boolean(
      value.link.leadId || value.link.companyId || value.link.contactId || value.link.opportunityId,
    );

    // A validação de verdade é do servidor. Avisar aqui evita a viagem só para receber o
    // mesmo `400` de volta — e não substitui a regra, que continua sendo dele.
    if (activityTypeRequiresContext(value.type) && !hasContext) {
      this.formErrors.set([
        'Este tipo precisa de ao menos um vínculo: lead, empresa, contato ou oportunidade.',
      ]);
      return;
    }

    const request = toActivityRequest(value, this.timeZone());

    this.saving.set(true);
    this.formErrors.set([]);
    const save$ = this.id
      ? this.activities.update(this.id, request)
      : this.activities.create(request);
    save$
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
        if (!activity) return;
        this.toasts.success('Atividade salva', 'A agenda comercial foi atualizada.');
        void this.router.navigate(['/app/activities'], {
          queryParams: activity.id ? { status: 'Open' } : undefined,
        });
      });
  }

  protected fieldError(controlName: keyof typeof this.form.controls): string | null {
    const control = this.form.controls[controlName];
    if (!control.touched && !control.dirty) return null;
    return (
      this.errorMapper.getApiError(control) ??
      (control.hasError('required') ? 'Campo obrigatorio.' : null)
    );
  }

  private patchActivity(activity: ActivityDto): void {
    const links = linkFromActivity(activity);
    this.initialLinks.set(links);
    this.form.patchValue({
      type: activity.type ?? 'Task',
      subject: activity.subject ?? '',
      body: activity.body ?? '',
      customLabel: activity.customLabel ?? '',
      priority: activity.priority ?? 'Normal',
      occurredAt: utcToZonedInput(activity.occurredAt, this.timeZone()),
      dueAt: utcToZonedInput(activity.dueAt, this.timeZone()),
      startAt: utcToZonedInput(activity.startAt, this.timeZone()),
      endAt: utcToZonedInput(activity.endAt, this.timeZone()),
      isAllDay: activity.isAllDay ?? false,
      recurrence: activity.recurrence ?? 'None',
      recurrenceInterval: activity.recurrenceInterval ?? 1,
      recurrenceUntil: utcToZonedInput(activity.recurrenceUntil, this.timeZone()),
      ownerUserId: activity.ownerUserId ?? '',
      link: links,
    });
  }

  private linkFromQuery(): EntityLinkValue {
    const query = this.route.snapshot.queryParamMap;
    return {
      leadId: query.get('leadId') ?? '',
      companyId: query.get('companyId') ?? '',
      contactId: query.get('contactId') ?? '',
      opportunityId: query.get('opportunityId') ?? '',
    };
  }

  private timeZone(): string {
    return this.preferences.preferences().timeZone;
  }
}

function linkFromActivity(activity: ActivityDto): EntityLinkValue {
  return {
    leadId: activity.leadId ?? '',
    companyId: activity.companyId ?? '',
    contactId: activity.contactId ?? '',
    opportunityId: activity.opportunityId ?? '',
  };
}
