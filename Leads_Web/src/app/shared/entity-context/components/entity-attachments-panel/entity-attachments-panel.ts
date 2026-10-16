import {
  Component,
  DestroyRef,
  Input,
  OnChanges,
  SimpleChanges,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import type { AttachmentPolicy } from '@core/api/generated';

import type { EntityAttachment, EntityContext } from '../../models/entity-context.model';
import { EntityAttachmentsService } from '../../services/entity-attachments.service';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-entity-attachments-panel',
  imports: [
    DateTimePipe,
    EmptyState,
    ErrorState,
    LoadingState,
    ReactiveFormsModule,
    TextField,
    TextareaField,
  ],
  templateUrl: './entity-attachments-panel.html',
  styleUrl: './entity-attachments-panel.scss',
})
export class EntityAttachmentsPanel implements OnChanges {
  @Input({ required: true }) context!: EntityContext;

  private readonly attachments = inject(EntityAttachmentsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly items = signal<readonly EntityAttachment[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly selectedFileName = signal('');
  protected readonly selectedFile = signal<File | null>(null);

  /**
   * O que o servidor aceita, dito pelo servidor.
   *
   * Sem isso, a tela ou mantinha a propria lista — que diverge no primeiro formato novo — ou
   * deixava a pessoa subir o arquivo inteiro para descobrir no fim que ele nao servia.
   */
  protected readonly policy = signal<AttachmentPolicy | null>(null);

  /** O que impede este arquivo de subir, dito antes de tentar. */
  protected readonly fileError = signal('');
  protected readonly form = new FormGroup({
    fileName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    contentType: new FormControl('', { nonNullable: true }),
    sizeBytes: new FormControl(0, { nonNullable: true, validators: [Validators.min(0)] }),
    externalReference: new FormControl('', { nonNullable: true }),
    notes: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    this.attachments
      .policy()
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((policy) => this.policy.set(policy));
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['context'] && this.context?.entityId) this.load();
  }

  /** Para o atributo `accept` do input: o filtro do sistema operacional, antes do clique. */
  protected acceptAttribute(): string {
    const policy = this.policy();
    return policy ? [...policy.allowedExtensions, ...policy.allowedContentTypes].join(',') : '';
  }

  protected maxSizeLabel(): string {
    const policy = this.policy();
    return policy ? `${Math.floor(policy.maxFileSizeBytes / (1024 * 1024))} MB` : '';
  }

  protected selectFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    // A recusa acontece antes do upload. Descobrir no fim do envio que o arquivo nao servia
    // custa o tempo do envio inteiro — e e o momento em que a pessoa menos espera perder.
    const rejection = this.rejectionFor(file);
    this.fileError.set(rejection);

    if (rejection) {
      input.value = '';
      this.selectedFile.set(null);
      this.selectedFileName.set('');
      return;
    }

    this.selectedFile.set(file);
    this.selectedFileName.set(file.name);
    this.form.patchValue({
      fileName: file.name,
      contentType: file.type || 'application/octet-stream',
      sizeBytes: file.size,
    });
  }

  /**
   * O motivo da recusa, na lingua de quem escolheu o arquivo.
   *
   * A checagem aqui é conveniência: quem decide continua sendo o servidor, que confere
   * extensão, tipo declarado e assinatura do conteúdo. Uma tela permissiva não afrouxa
   * nada; uma tela silenciosa custa um upload inteiro.
   */
  private rejectionFor(file: File): string {
    const policy = this.policy();
    if (!policy) return '';

    if (file.size > policy.maxFileSizeBytes) {
      return `Arquivo maior que o limite de ${this.maxSizeLabel()}.`;
    }

    const extension = file.name.includes('.')
      ? file.name.slice(file.name.lastIndexOf('.')).toLowerCase()
      : '';

    if (!policy.allowedExtensions.some((allowed) => allowed.toLowerCase() === extension)) {
      return `Formato não aceito. Envie um destes: ${policy.allowedExtensions.join(', ')}.`;
    }

    return '';
  }

  protected createAttachment(): void {
    if (!this.auth.can('attachments.write')) return;
    if (this.fileError()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const file = this.selectedFile();
    const details = {
      externalReference: value.externalReference.trim() || null,
      notes: value.notes.trim() || null,
    };
    const request = file
      ? this.attachments.upload(this.context, file, details)
      : this.attachments.create(this.context, {
          fileName: value.fileName.trim(),
          contentType: value.contentType.trim() || 'application/octet-stream',
          sizeBytes: value.sizeBytes,
          ...details,
        });

    this.saving.set(true);
    request
      .pipe(
        catchError(() => {
          this.toasts.error(
            'Não foi possível enviar o anexo',
            'Revise o arquivo e tente novamente.',
          );
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((attachment) => {
        if (!attachment) return;

        this.items.set([attachment, ...this.items()]);
        this.form.reset({
          fileName: '',
          contentType: '',
          sizeBytes: 0,
          externalReference: '',
          notes: '',
        });
        this.selectedFileName.set('');
        this.selectedFile.set(null);
        this.fileError.set('');
        this.toasts.success(
          'Anexo registrado',
          file ? 'O arquivo foi enviado para a entidade.' : 'A referência foi documentada.',
        );
        this.load(true);
      });
  }

  protected download(attachment: EntityAttachment): void {
    if (!attachment.id) return;

    this.attachments
      .download(attachment.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível baixar o anexo', 'Tente novamente em instantes.');
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((content) => {
        if (!content) return;

        const url = URL.createObjectURL(content);
        const link = document.createElement('a');
        link.href = url;
        link.download = attachment.fileName ?? 'anexo';
        link.click();
        URL.revokeObjectURL(url);
      });
  }

  private load(keepExisting = false): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.attachments
      .list(this.context)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar anexos.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => {
        const nextItems = page?.items ?? [];
        if (keepExisting && !nextItems.length && this.items().length) return;
        this.items.set(nextItems);
      });
  }
}
