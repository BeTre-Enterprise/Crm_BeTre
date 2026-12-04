import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  Input,
  OnChanges,
  SimpleChanges,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { InlineMessage } from '@shared/ui/feedback/inline-message/inline-message';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import {
  LeadWhatsAppService,
  type LeadWhatsAppMessage,
  type LeadWhatsAppStatus,
} from '../../services/lead-whatsapp.service';

/**
 * Conversa do WhatsApp do lead.
 *
 * Só aparece para leads que vieram do número da BeTre. A resposta livre só é permitida
 * até 24 h depois da última mensagem do cliente (regra da Meta; fora disso seria preciso
 * um modelo aprovado e pago), então o painel diz quanto tempo resta em vez de esconder o campo.
 */
@Component({
  selector: 'app-lead-whatsapp-panel',
  imports: [
    DateTimePipe,
    ErrorState,
    InlineMessage,
    LoadingState,
    ReactiveFormsModule,
    TextareaField,
  ],
  templateUrl: './lead-whatsapp-panel.html',
  styleUrl: './lead-whatsapp-panel.scss',
})
export class LeadWhatsAppPanel implements OnChanges {
  static readonly maxLength = 4000;

  @Input({ required: true }) leadId!: string;

  private readonly service = inject(LeadWhatsAppService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly status = signal<LeadWhatsAppStatus | null>(null);
  protected readonly loading = signal(false);
  protected readonly sending = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly sendError = signal('');
  protected readonly messages = computed<readonly LeadWhatsAppMessage[]>(
    () => this.status()?.messages ?? [],
  );
  protected readonly canReply = computed(() => {
    const s = this.status();
    return !!s && s.botEnabled && s.windowOpen && !s.optedOut;
  });

  protected readonly text = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(LeadWhatsAppPanel.maxLength)],
  });

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['leadId'] && this.leadId) {
      this.load();
    }
  }

  protected send(): void {
    if (!this.auth.can('leads.write') || !this.canReply()) return;

    const value = this.text.value.trim();
    if (!value || this.text.invalid) {
      this.text.markAsTouched();
      return;
    }

    this.sending.set(true);
    this.sendError.set('');
    this.service
      .send(this.leadId, value)
      .pipe(
        catchError((error: unknown) => {
          this.sendError.set(this.describe(error));
          this.load(true);
          return of(null);
        }),
        finalize(() => this.sending.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((message) => {
        if (!message) return;
        this.text.reset('');
        this.toasts.success('Mensagem enviada', 'O cliente recebeu pelo WhatsApp da BeTre.');
        this.load(true);
      });
  }

  protected refresh(): void {
    this.load(true);
  }

  private load(silent = false): void {
    if (!silent) this.loading.set(true);
    this.errorMessage.set('');
    this.service
      .status(this.leadId)
      .pipe(
        catchError(() => {
          if (!silent) this.errorMessage.set('Não foi possível carregar a conversa do WhatsApp.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((status) => {
        if (status) this.status.set(status);
      });
  }

  private describe(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const message = (error.error as { message?: unknown } | null)?.message;
      if (typeof message === 'string' && message.trim()) return message;
    }
    return 'Não foi possível enviar agora. Tente de novo em alguns minutos.';
  }
}
