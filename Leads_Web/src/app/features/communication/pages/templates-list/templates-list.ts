import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type {
  CommunicationChannel,
  CommunicationTemplateCategory,
  CommunicationTemplateDto,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { StatusPill } from '@shared/ui/status-pill/status-pill';

import {
  AUTOMATION_VARIABLES,
  CHANNEL_LABEL,
  PURPOSE_LABEL,
  TEMPLATE_CATEGORY_LABEL,
} from '../../models/communication-admin.labels';
import { CommunicationAdminService } from '../../services/communication-admin.service';

/**
 * As mensagens que o sistema manda em nome da empresa.
 *
 * A lista existe antes do editor porque a primeira pergunta de quem chega aqui não é "como
 * escrevo um template", e sim "o que a gente está mandando hoje". O estado — ativo ou não —
 * fica no mesmo lugar da resposta.
 */
@Component({
  selector: 'app-communication-templates-page',
  imports: [
    ActionButton,
    CanDirective,
    EmptyState,
    ErrorState,
    FormErrorSummary,
    LoadingState,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    StatusPill,
    TextField,
    TextareaField,
  ],
  templateUrl: './templates-list.html',
  styleUrl: './templates-list.scss',
})
export class CommunicationTemplatesPage {
  private readonly service = inject(CommunicationAdminService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  protected readonly auth = inject(AuthService);

  protected readonly templates = signal<readonly CommunicationTemplateDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly composerOpen = signal(false);
  protected readonly formError = signal('');

  protected readonly channelLabel = CHANNEL_LABEL;
  protected readonly purposeLabel = PURPOSE_LABEL;
  protected readonly categoryLabel = TEMPLATE_CATEGORY_LABEL;
  protected readonly variables = AUTOMATION_VARIABLES;

  protected readonly categoryOptions: readonly SelectOption[] = (
    Object.keys(TEMPLATE_CATEGORY_LABEL) as CommunicationTemplateCategory[]
  ).map((value) => ({ value, label: TEMPLATE_CATEGORY_LABEL[value] }));

  protected readonly channelOptions: readonly SelectOption[] = (
    Object.keys(CHANNEL_LABEL) as CommunicationChannel[]
  ).map((value) => ({ value, label: CHANNEL_LABEL[value] }));

  protected readonly form = this.fb.nonNullable.group({
    code: ['', [Validators.required, Validators.maxLength(60)]],
    name: ['', [Validators.required, Validators.maxLength(120)]],
    category: ['PersonBirthday', Validators.required],
    channel: ['Email', Validators.required],
    subject: ['', Validators.maxLength(200)],
    body: ['', [Validators.required, Validators.maxLength(8000)]],
    variables: [''],
  });

  /** WhatsApp não tem assunto; oferecer o campo criaria um dado que nunca sai. */
  protected readonly subjectEnabled = computed(() => this.form.controls.channel.value === 'Email');

  protected readonly active = computed(() => this.templates().filter((t) => t.isActive));
  protected readonly inactive = computed(() => this.templates().filter((t) => !t.isActive));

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
    const isEmail = raw.channel === 'Email';

    if (isEmail && !raw.subject.trim()) {
      this.formError.set('Um e-mail precisa de assunto.');
      return;
    }

    this.saving.set(true);
    this.formError.set('');

    this.service
      .createTemplate({
        code: raw.code.trim(),
        name: raw.name.trim(),
        category: raw.category as CommunicationTemplateCategory,
        channel: raw.channel as CommunicationChannel,

        // Toda automação de relacionamento exige esta finalidade, e a API recusa a regra com
        // template transacional. Oferecer a escolha aqui seria oferecer um caminho que termina
        // em erro na tela seguinte.
        purpose: 'CommercialRelationship',
        subject: isEmail ? raw.subject.trim() : null,
        body: raw.body,
        variables: this.parseVariables(raw.variables),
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
          'Template criado',
          'Ele nasce inativo: confira o preview antes de ativar.',
        );
        this.form.reset({ category: 'PersonBirthday', channel: 'Email' });
        this.composerOpen.set(false);
        this.load();
      });
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.service
      .listTemplates()
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar os templates.');
          return of<CommunicationTemplateDto[]>([]);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((templates) => this.templates.set(templates));
  }

  /** Uma variável por linha ou separadas por vírgula: as duas formas são naturais. */
  private parseVariables(raw: string): string[] {
    return raw
      .split(/[\n,]/)
      .map((name) => name.trim())
      .filter((name) => name.length > 0);
  }

  private messageOf(error: unknown): string {
    const message = (error as { error?: { message?: string } })?.error?.message;
    return message || 'Não foi possível salvar o template.';
  }
}
