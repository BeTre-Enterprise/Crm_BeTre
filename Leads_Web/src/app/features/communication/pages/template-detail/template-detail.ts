import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type {
  CommunicationTemplateDto,
  CommunicationTemplatePreviewDto,
  CommunicationTemplateRevisionDto,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { StatusPill } from '@shared/ui/status-pill/status-pill';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import {
  AUTOMATION_VARIABLES,
  CHANNEL_LABEL,
  PURPOSE_LABEL,
  RENDER_FAILURE_LABEL,
  TEMPLATE_CATEGORY_LABEL,
} from '../../models/communication-admin.labels';
import { CommunicationAdminService } from '../../services/communication-admin.service';

/**
 * O texto de um template, e o que ele vira.
 *
 * O preview é a peça central desta tela, e não um extra. Um template só pode ser ativado
 * depois que alguém viu o que ele produz — e o preview é onde o "faltou o nome do contato"
 * aparece, em vez de aparecer semanas depois como envio pulado.
 */
@Component({
  selector: 'app-communication-template-detail-page',
  imports: [
    ActionButton,
    CanDirective,
    DateTimePipe,
    ErrorState,
    FormErrorSummary,
    LoadingState,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    StatusPill,
    TextField,
    TextareaField,
  ],
  templateUrl: './template-detail.html',
  styleUrl: './template-detail.scss',
})
export class CommunicationTemplateDetailPage {
  private readonly service = inject(CommunicationAdminService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  protected readonly auth = inject(AuthService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly template = signal<CommunicationTemplateDto | null>(null);
  protected readonly revisions = signal<readonly CommunicationTemplateRevisionDto[]>([]);
  protected readonly preview = signal<CommunicationTemplatePreviewDto | null>(null);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly previewing = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formError = signal('');
  protected readonly historyOpen = signal(false);

  protected readonly channelLabel = CHANNEL_LABEL;
  protected readonly purposeLabel = PURPOSE_LABEL;
  protected readonly categoryLabel = TEMPLATE_CATEGORY_LABEL;
  protected readonly renderFailureLabel = RENDER_FAILURE_LABEL;
  protected readonly knownVariables = AUTOMATION_VARIABLES;

  protected readonly revisionForm = this.fb.nonNullable.group({
    subject: ['', Validators.maxLength(200)],
    body: ['', [Validators.required, Validators.maxLength(8000)]],
    variables: [''],
  });

  /** Os valores fictícios do preview, um campo por variável declarada. */
  protected readonly previewValues = signal<Record<string, string>>({});

  protected readonly isEmail = computed(() => this.template()?.channel === 'Email');

  protected readonly declaredVariables = computed(
    () => this.template()?.currentRevision?.variables ?? [],
  );

  /**
   * As variáveis que a automação não sabe preencher.
   *
   * Mostradas aqui, e não só quando alguém tenta ligar a regra: descobrir na ativação já é
   * tarde — o texto já foi escrito.
   */
  protected readonly unsupportedVariables = computed(() =>
    this.declaredVariables().filter(
      (name) => !AUTOMATION_VARIABLES.some((variable) => variable.name === name),
    ),
  );

  constructor() {
    this.load();
  }

  protected activate(): void {
    this.mutate(this.service.activateTemplate(this.id), 'Template ativado');
  }

  protected deactivate(): void {
    this.mutate(
      this.service.deactivateTemplate(this.id),
      'Template fora de circulação',
      'Automação nova não o encontra. Os envios antigos continuam apontando para a revisão que usaram.',
    );
  }

  protected saveRevision(): void {
    if (this.revisionForm.invalid) {
      this.revisionForm.markAllAsTouched();
      return;
    }

    const raw = this.revisionForm.getRawValue();
    if (this.isEmail() && !raw.subject.trim()) {
      this.formError.set('Um e-mail precisa de assunto.');
      return;
    }

    this.saving.set(true);
    this.formError.set('');

    this.service
      .addRevision(this.id, {
        subject: this.isEmail() ? raw.subject.trim() : null,
        body: raw.body,
        variables: raw.variables
          .split(/[\n,]/)
          .map((name) => name.trim())
          .filter((name) => name.length > 0),
      })
      .pipe(
        catchError((error: unknown) => {
          this.formError.set(this.messageOf(error));
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.toasts.success(
          'Revisão criada',
          'A revisão anterior continua registrada nos envios que a usaram.',
        );
        this.preview.set(null);
        this.load();
      });
  }

  protected setPreviewValue(name: string, value: string): void {
    this.previewValues.update((values) => ({ ...values, [name]: value }));
  }

  protected runPreview(): void {
    this.previewing.set(true);

    this.service
      .preview(this.id, this.previewValues())
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível gerar o preview', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => this.previewing.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((preview) => {
        if (preview) this.preview.set(preview);
      });
  }

  protected toggleHistory(): void {
    const opening = !this.historyOpen();
    this.historyOpen.set(opening);
    if (opening && !this.revisions().length) this.loadRevisions();
  }

  private mutate(
    request: ReturnType<CommunicationAdminService['activateTemplate']>,
    title: string,
    message = 'O estado do template foi atualizado.',
  ): void {
    this.saving.set(true);

    request
      .pipe(
        catchError((error: unknown) => {
          this.toasts.error('Não foi possível concluir', this.messageOf(error));
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.template.set(updated);
        this.toasts.success(title, message);
      });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.service
      .getTemplate(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o template.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((template) => {
        if (!template) return;
        this.template.set(template);

        this.revisionForm.reset({
          subject: template.currentRevision?.subject ?? '',
          body: template.currentRevision?.body ?? '',
          variables: (template.currentRevision?.variables ?? []).join('\n'),
        });

        // Os campos de preview nascem vazios de propósito: preenchê-los com "Ana" faria o
        // preview passar sempre, e é exatamente a variável esquecida que ele deve revelar.
        this.previewValues.set(
          Object.fromEntries((template.currentRevision?.variables ?? []).map((name) => [name, ''])),
        );

        if (this.historyOpen()) this.loadRevisions();
      });
  }

  private loadRevisions(): void {
    this.service
      .revisions(this.id)
      .pipe(
        catchError(() => of<CommunicationTemplateRevisionDto[]>([])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((revisions) => this.revisions.set(revisions));
  }

  private messageOf(error: unknown): string {
    const message = (error as { error?: { message?: string } })?.error?.message;
    return message || 'Revise os campos e tente novamente.';
  }
}
