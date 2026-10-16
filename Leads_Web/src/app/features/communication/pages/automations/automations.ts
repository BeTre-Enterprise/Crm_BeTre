import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, finalize, forkJoin, of } from 'rxjs';

import type {
  AutomationRuleDto,
  AutomationRuleType,
  CommunicationDeliveryDto,
  CommunicationTemplateDto,
  DeliveryStatus,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import {
  CHANNEL_LABEL,
  DELIVERY_STATUS_LABEL,
  FAILURE_KIND_LABEL,
  HOURS,
  RULE_TYPE_HINT,
  RULE_TYPE_LABEL,
  SKIP_REASON_LABEL,
} from '../../models/communication-admin.labels';
import { CommunicationAdminService } from '../../services/communication-admin.service';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { Listbox } from '@shared/ui/forms/listbox/listbox';

/**
 * As regras que mandam mensagem sozinhas, e o que elas fizeram.
 *
 * As duas coisas na mesma tela porque a pergunta que traz alguém aqui quase nunca é "quero
 * criar uma regra": é "isso está mandando o quê?". O painel de execução responde essa, e a
 * lista de regras responde a seguinte.
 */
@Component({
  selector: 'app-communication-automations-page',
  imports: [
    ActionButton,
    CanDirective,
    DateTimePipe,
    EmptyState,
    ErrorState,
    FormErrorSummary,
    FormField,
    Listbox,
    LoadingState,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    StatusPill,
    TextField,
  ],
  templateUrl: './automations.html',
  styleUrl: './automations.scss',
})
export class CommunicationAutomationsPage {
  private readonly service = inject(CommunicationAdminService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  protected readonly auth = inject(AuthService);

  protected readonly rules = signal<readonly AutomationRuleDto[]>([]);
  protected readonly templates = signal<readonly CommunicationTemplateDto[]>([]);
  protected readonly deliveries = signal<readonly CommunicationDeliveryDto[]>([]);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formError = signal('');
  protected readonly composerOpen = signal(false);
  protected readonly statusFilter = signal<DeliveryStatus | ''>('');

  protected readonly typeLabel = RULE_TYPE_LABEL;
  protected readonly typeHint = RULE_TYPE_HINT;
  protected readonly channelLabel = CHANNEL_LABEL;
  protected readonly statusLabel = DELIVERY_STATUS_LABEL;
  protected readonly skipLabel = SKIP_REASON_LABEL;
  protected readonly failureLabel = FAILURE_KIND_LABEL;
  protected readonly hours = HOURS;

  protected readonly typeOptions: readonly SelectOption[] = (
    Object.keys(RULE_TYPE_LABEL) as AutomationRuleType[]
  ).map((value) => ({ value, label: RULE_TYPE_LABEL[value] }));

  protected readonly statusOptions: readonly SelectOption[] = [
    { value: '', label: 'Todos os estados' },
    ...(Object.keys(DELIVERY_STATUS_LABEL) as DeliveryStatus[]).map((value) => ({
      value,
      label: DELIVERY_STATUS_LABEL[value],
    })),
  ];

  /**
   * Só templates ativos podem ser escolhidos.
   *
   * A API recusa ligar a regra com template inativo, e oferecer a opção aqui seria oferecer um
   * caminho que termina em erro na tela seguinte.
   */
  protected readonly templateOptions = computed<readonly SelectOption[]>(() =>
    this.templates()
      .filter((template) => template.isActive)
      .map((template) => ({ value: template.id, label: `${template.name} (${template.code})` })),
  );

  /** De onde a regra escolhida tira o público. O tipo decide; não há critério configurável. */
  protected hintForSelectedType(): string {
    return RULE_TYPE_HINT[this.form.controls.type.value as AutomationRuleType] ?? '';
  }

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    type: ['PersonBirthday', Validators.required],
    templateId: ['', Validators.required],
    sendHourLocal: ['9', Validators.required],
  });

  constructor() {
    this.load();
  }

  protected toggleComposer(): void {
    this.composerOpen.update((open) => !open);
    this.formError.set('');
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.saving.set(true);
    this.formError.set('');

    this.service
      .createRule({
        name: raw.name.trim(),
        type: raw.type as AutomationRuleType,
        templateId: raw.templateId,
        sendHourLocal: Number(raw.sendHourLocal),
      })
      .pipe(
        catchError((error: unknown) => {
          this.formError.set(this.messageOf(error));
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((created) => {
        if (!created) return;
        this.toasts.success(
          'Regra criada',
          'Ela nasce desligada: ligue quando o template estiver conferido.',
        );
        this.form.reset({ type: 'PersonBirthday', sendHourLocal: '9' });
        this.composerOpen.set(false);
        this.load();
      });
  }

  protected toggleRule(rule: AutomationRuleDto): void {
    const request = rule.isActive
      ? this.service.deactivateRule(rule.id)
      : this.service.activateRule(rule.id);

    this.saving.set(true);

    request
      .pipe(
        catchError((error: unknown) => {
          // A recusa da API é informação, e não ruído: ela diz exatamente o que falta para a
          // regra poder ser ligada.
          this.toasts.error('Não foi possível concluir', this.messageOf(error));
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.toasts.success(
          updated.isActive ? 'Regra ligada' : 'Regra desligada',
          updated.isActive
            ? 'As preferências do contato continuam decidindo quem recebe.'
            : 'Ela para de produzir envio e continua explicando os que já produziu.',
        );
        this.load();
      });
  }

  /** Só é oferecido quando o próprio registro traz `canRetry`. */
  protected retry(delivery: CommunicationDeliveryDto): void {
    this.saving.set(true);

    this.service
      .retry(delivery.id)
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível reenviar', this.messageOf(error));
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.toasts.success(
          updated.status === 'Sent' ? 'Mensagem enviada' : 'Tentativa registrada',
          'A preferência do contato foi conferida de novo antes do reenvio.',
        );
        this.loadDeliveries();
      });
  }

  protected setStatusFilter(value: string): void {
    this.statusFilter.set((value || '') as DeliveryStatus | '');
    this.loadDeliveries();
  }

  protected statusTone(status: DeliveryStatus): StatusPillTone {
    switch (status) {
      case 'Sent':
        return 'success';
      case 'Failed':
        return 'danger';
      // `Skipped` não é falha: é a decisão correta registrada. Pintá-lo de vermelho faria o
      // painel parecer um incidente todo dia, e o passo seguinte é ninguém mais olhar.
      case 'Skipped':
      case 'Cancelled':
        return 'muted';
      default:
        return 'brand';
    }
  }

  /** O motivo em uma frase: o que aconteceu, e não o nome técnico do enum. */
  protected reasonOf(delivery: CommunicationDeliveryDto): string {
    if (delivery.status === 'Skipped' || delivery.status === 'Cancelled')
      return SKIP_REASON_LABEL[delivery.skipReason];

    if (delivery.status === 'Failed') return FAILURE_KIND_LABEL[delivery.failureKind];

    return '';
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    forkJoin({
      rules: this.service.listRules(),
      templates: this.service.listTemplates(),
    })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar as automações.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (!result) return;
        this.rules.set(result.rules);
        this.templates.set(result.templates);
      });

    this.loadDeliveries();
  }

  private loadDeliveries(): void {
    const status = this.statusFilter();

    this.service
      .deliveries({ status: status || undefined, take: 50 })
      .pipe(
        // O histórico que não carregou não pode derrubar a tela: as regras continuam
        // legíveis, e é nelas que se liga e desliga.
        catchError(() => of<CommunicationDeliveryDto[]>([])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((deliveries) => this.deliveries.set(deliveries));
  }

  private messageOf(error: unknown): string {
    const message = (error as { error?: { message?: string } })?.error?.message;
    return message || 'Tente novamente em instantes.';
  }
}
