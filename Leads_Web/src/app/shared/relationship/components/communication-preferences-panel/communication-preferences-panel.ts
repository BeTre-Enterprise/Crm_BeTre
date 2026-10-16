import { Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, forkJoin, of } from 'rxjs';

import type {
  CommunicationChannel,
  CommunicationDecisionDto,
  CommunicationPreferenceChangeDto,
  CommunicationPreferenceDto,
  CommunicationPurpose,
  CommunicationState,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import {
  CHANNEL_LABEL,
  DENIAL_REASON_LABEL,
  PURPOSE_HINT,
  PURPOSE_LABEL,
  STATE_HINT,
  STATE_LABEL,
} from '../../models/relationship.labels';
import { RelationshipService } from '../../services/relationship.service';

const CHANNELS: readonly CommunicationChannel[] = ['Email', 'WhatsApp'];
const PURPOSES: readonly CommunicationPurpose[] = ['CommercialRelationship', 'Transactional'];

/** Uma linha da tela: canal inteiro (`purpose` nulo) ou uma finalidade dentro dele. */
interface PreferenceRow {
  readonly channel: CommunicationChannel;
  readonly purpose: CommunicationPurpose | null;
  readonly title: string;
  readonly hint: string;
  readonly state: CommunicationState;
  readonly changedAt: string | null;
  /** Só existe para linha de finalidade: a resposta do servidor sobre poder enviar. */
  readonly decision: CommunicationDecisionDto | null;
}

/** O que uma mudança pendente está esperando confirmar. */
interface PendingChange {
  readonly channel: CommunicationChannel;
  readonly purpose: CommunicationPurpose | null;
  readonly state: CommunicationState;
  readonly title: string;
  readonly message: string;
}

/**
 * O que esta pessoa aceita receber, por canal e por finalidade.
 *
 * Dois cuidados moldam a tela.
 *
 * O primeiro é que **silêncio não é permissão**. `Sem resposta` aparece com todas as
 * letras dizendo que ninguém perguntou — porque a leitura natural de um campo vazio é
 * "pode mandar", e é exatamente essa leitura que transforma uma base de contatos em lista
 * de disparo.
 *
 * O segundo é que a decisão de poder enviar **não é recalculada aqui**. A tela mostra os
 * estados registrados e pergunta ao servidor, por canal e finalidade, se pode enviar e por
 * quê. Reimplementar a regra no front seria criar uma segunda fonte de verdade, e a que o
 * disparo real usa é a do servidor.
 */
@Component({
  selector: 'app-communication-preferences-panel',
  imports: [ConfirmDialog, DateTimePipe, ErrorState, LoadingState, ReactiveFormsModule, TextField],
  templateUrl: './communication-preferences-panel.html',
  styleUrl: './communication-preferences-panel.scss',
})
export class CommunicationPreferencesPanel {
  readonly contactId = input.required<string>();

  private readonly relationship = inject(RelationshipService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  protected readonly auth = inject(AuthService);

  protected readonly channels = CHANNELS;
  protected readonly channelLabel = CHANNEL_LABEL;
  protected readonly stateLabel = STATE_LABEL;
  protected readonly stateHint = STATE_HINT;
  protected readonly purposeLabel = PURPOSE_LABEL;
  protected readonly denialLabel = DENIAL_REASON_LABEL;

  private readonly preferences = signal<readonly CommunicationPreferenceDto[]>([]);
  private readonly decisions = signal<readonly CommunicationDecisionDto[]>([]);

  protected readonly history = signal<readonly CommunicationPreferenceChangeDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly historyOpen = signal(false);
  protected readonly historyLoading = signal(false);
  protected readonly pending = signal<PendingChange | null>(null);

  /** A autorização em aberto: qual linha está pedindo base legal. */
  protected readonly authorizing = signal<{
    channel: CommunicationChannel;
    purpose: CommunicationPurpose | null;
    title: string;
  } | null>(null);

  protected readonly consentForm = this.fb.nonNullable.group({
    legalBasis: ['', [Validators.required, Validators.maxLength(80)]],
    evidence: ['', Validators.maxLength(500)],
  });

  protected readonly canRecordPreference = computed(() => this.auth.can('contacts.write'));

  /**
   * Base legal e evidência são metadado de conformidade, não informação comercial. Quem
   * cuida da carteira precisa saber que a pessoa pediu para sair e quando; sob qual artigo
   * o consentimento foi registrado é outra pergunta, de outro perfil.
   */
  protected readonly canSeeLegalMetadata = computed(() => this.auth.can('lgpd.read'));

  constructor() {
    let lastId = '';
    effect(() => {
      const id = this.contactId();
      if (!id || id === lastId) return;
      lastId = id;
      this.load();
    });
  }

  /** As linhas de um canal: o canal inteiro primeiro, depois cada finalidade. */
  protected rowsFor(channel: CommunicationChannel): readonly PreferenceRow[] {
    const channelRow: PreferenceRow = {
      channel,
      purpose: null,
      title: 'Canal inteiro',
      hint: 'Vale para tudo que sairia por aqui, qualquer que seja a finalidade.',
      state: this.stateOf(channel, null),
      changedAt: this.changedAtOf(channel, null),
      decision: null,
    };

    const purposeRows = PURPOSES.map<PreferenceRow>((purpose) => ({
      channel,
      purpose,
      title: PURPOSE_LABEL[purpose],
      hint: PURPOSE_HINT[purpose],
      state: this.stateOf(channel, purpose),
      changedAt: this.changedAtOf(channel, purpose),
      decision:
        this.decisions().find((d) => d.channel === channel && d.purpose === purpose) ?? null,
    }));

    return [channelRow, ...purposeRows];
  }

  protected evidenceOf(channel: CommunicationChannel, purpose: CommunicationPurpose | null) {
    return this.entry(channel, purpose);
  }

  protected startAuthorize(row: PreferenceRow): void {
    if (!this.canRecordPreference()) return;
    this.consentForm.reset({ legalBasis: '', evidence: '' });
    this.authorizing.set({ channel: row.channel, purpose: row.purpose, title: row.title });
  }

  protected cancelAuthorize(): void {
    this.authorizing.set(null);
  }

  protected confirmAuthorize(): void {
    const target = this.authorizing();
    if (!target) return;

    if (this.consentForm.invalid) {
      this.consentForm.markAllAsTouched();
      return;
    }

    const { legalBasis, evidence } = this.consentForm.getRawValue();
    this.record(target.channel, target.purpose, 'OptIn', legalBasis.trim(), evidence.trim());
    this.authorizing.set(null);
  }

  /**
   * Opt-out e bloqueio passam por confirmação porque são a resposta a um pedido da pessoa,
   * e registrá-los por engano é registrar uma vontade que ela não manifestou.
   */
  protected requestOptOut(row: PreferenceRow): void {
    if (!this.canRecordPreference()) return;

    this.pending.set({
      channel: row.channel,
      purpose: row.purpose,
      state: 'OptOut',
      title: `Registrar saída — ${this.channelLabel[row.channel]}`,
      message:
        row.purpose === null
          ? 'Nada de relacionamento sai mais por este canal. Respostas a pedidos da própria pessoa continuam valendo.'
          : `Nada de ${PURPOSE_LABEL[row.purpose].toLowerCase()} sai mais por ${this.channelLabel[row.channel]}.`,
    });
  }

  protected requestBlock(row: PreferenceRow): void {
    if (!this.canRecordPreference()) return;

    this.pending.set({
      channel: row.channel,
      purpose: row.purpose,
      state: 'Blocked',
      title: `Bloquear — ${this.channelLabel[row.channel]}`,
      message:
        'Bloqueio é mais forte que a saída: nem resposta a um pedido da própria pessoa sai por aqui. Use quando o endereço não deve mais ser usado.',
    });
  }

  protected confirmPending(): void {
    const change = this.pending();
    if (!change) return;

    this.record(change.channel, change.purpose, change.state, null, null);
    this.pending.set(null);
  }

  protected cancelPending(): void {
    this.pending.set(null);
  }

  protected toggleHistory(): void {
    const opening = !this.historyOpen();
    this.historyOpen.set(opening);
    if (opening && !this.history().length) this.loadHistory();
  }

  private record(
    channel: CommunicationChannel,
    purpose: CommunicationPurpose | null,
    state: CommunicationState,
    legalBasis: string | null,
    evidence: string | null,
  ): void {
    this.saving.set(true);

    this.relationship
      .recordPreference(this.contactId(), {
        channel,
        purpose,
        state,
        legalBasis: legalBasis || null,
        evidence: evidence || null,
        source: 'crm',
      })
      .pipe(
        catchError(() => {
          this.toasts.error(
            'Não foi possível registrar',
            'A preferência continua como estava. Tente novamente.',
          );
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((saved) => {
        if (!saved) return;
        this.toasts.success('Preferência registrada', STATE_HINT[state]);

        // Recarrega inclusive as decisões: mudar o canal inteiro muda o que sai em cada
        // finalidade, e mostrar o estado novo com a decisão velha seria mentir.
        this.load();
        if (this.historyOpen()) this.loadHistory();
      });
  }

  private stateOf(
    channel: CommunicationChannel,
    purpose: CommunicationPurpose | null,
  ): CommunicationState {
    return this.entry(channel, purpose)?.state ?? 'Unknown';
  }

  private changedAtOf(
    channel: CommunicationChannel,
    purpose: CommunicationPurpose | null,
  ): string | null {
    const entry = this.entry(channel, purpose);
    return entry?.changedAt ?? entry?.recordedAt ?? null;
  }

  private entry(
    channel: CommunicationChannel,
    purpose: CommunicationPurpose | null,
  ): CommunicationPreferenceDto | undefined {
    return this.preferences().find(
      (preference) => preference.channel === channel && (preference.purpose ?? null) === purpose,
    );
  }

  private load(): void {
    const id = this.contactId();
    if (!id) return;

    this.loading.set(true);
    this.errorMessage.set('');

    forkJoin({
      preferences: this.relationship.preferences(id),
      decisions: forkJoin(
        CHANNELS.flatMap((channel) =>
          PURPOSES.map((purpose) => this.relationship.canSend(id, channel, purpose)),
        ),
      ),
    })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar as preferências de comunicação.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (!result) return;
        this.preferences.set(result.preferences);
        this.decisions.set(result.decisions);
      });
  }

  private loadHistory(): void {
    this.historyLoading.set(true);

    this.relationship
      .preferenceHistory(this.contactId())
      .pipe(
        // Histórico que não carregou não pode derrubar a tela: os estados atuais, que são
        // o que decide o disparo, continuam legíveis acima.
        catchError(() => of<CommunicationPreferenceChangeDto[]>([])),
        finalize(() => this.historyLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((changes) => this.history.set(changes));
  }
}
