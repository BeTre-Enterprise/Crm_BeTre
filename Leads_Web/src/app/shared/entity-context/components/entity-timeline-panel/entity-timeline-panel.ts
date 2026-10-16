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
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import type { EntityContext, EntityTimelineItem } from '../../models/entity-context.model';
import {
  groupTimelineByPeriod,
  timelineChannelLabel,
  timelineEventKind,
  timelineEventLabel,
  TIMELINE_KIND_GLYPHS,
  TIMELINE_KIND_LABELS,
  type TimelineEventKind,
} from '../../models/timeline-catalog';
import { EntityTimelineService } from '../../services/timeline.service';
import { Listbox } from '@shared/ui/forms/listbox/listbox';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

/**
 * O histórico comercial de um registro.
 *
 * Três mudanças de leitura em relação à versão anterior.
 *
 * A timeline agora distingue o que o sistema constatou, o que alguém registrou e o
 * documento que entrou. Antes tudo virava cartão com o mesmo peso, e cada linha sem
 * descrição ganhava o texto "Evento operacional registrado." — uma frase que não informa
 * nada e ocupa a altura de uma que informaria.
 *
 * Agrupa por proximidade em vez de listar trinta datas: "Hoje", "Esta semana", "Junho de
 * 2026". A pessoa não deveria calcular há quanto tempo foi.
 *
 * E os filtros valem para qualquer entidade, não só para oportunidade. Filtrar por tipo,
 * canal e período é como se acha uma conversa específica num relacionamento de dois anos.
 */
@Component({
  selector: 'app-entity-timeline-panel',
  imports: [DateField, DateTimePipe, EmptyState, ErrorState, FormField, Listbox, LoadingState, ReactiveFormsModule, RouterLink],
  templateUrl: './entity-timeline-panel.html',
  styleUrl: './entity-timeline-panel.scss',
})
export class EntityTimelinePanel implements OnChanges {
  @Input({ required: true }) context!: EntityContext;

  private readonly timeline = inject(EntityTimelineService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly items = signal<readonly EntityTimelineItem[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly page = signal(1);
  protected readonly total = signal(0);
  protected readonly pageSize = 10;

  /** Recorte por proximidade; o cabeçalho é onde a leitura para. */
  protected readonly groups = computed(() => groupTimelineByPeriod(this.items()));

  protected readonly eventTypes = [
    { value: '', label: 'Todos os tipos' },
    { value: 'Contact', label: 'Contato' },
    { value: 'Message', label: 'Mensagem' },
    { value: 'Meeting', label: 'Reunião' },
    { value: 'MeetingMinutes', label: 'Ata' },
    { value: 'Note', label: 'Anotação' },
    { value: 'Attachment', label: 'Anexo' },
    { value: 'ActivityCreated', label: 'Atividade registrada' },
    { value: 'ActivityCompleted', label: 'Atividade concluída' },
    { value: 'OpportunityStageChanged', label: 'Mudança de etapa' },
    { value: 'ProposalSent', label: 'Proposta enviada' },
    { value: 'Other', label: 'Outro' },
  ] as const;

  protected readonly channels = [
    { value: '', label: 'Todos os canais' },
    { value: 'WhatsApp', label: 'WhatsApp' },
    { value: 'Email', label: 'E-mail' },
    { value: 'Phone', label: 'Ligação' },
    { value: 'Meeting', label: 'Reunião' },
    { value: 'InPerson', label: 'Presencial' },
    { value: 'Other', label: 'Outro' },
  ] as const;

  /** Tipos que uma pessoa pode registrar à mão — o sistema constata o resto sozinho. */
  protected readonly manualTypes = [
    { value: 'Contact', label: 'Contato' },
    { value: 'Message', label: 'Mensagem' },
    { value: 'Meeting', label: 'Reunião' },
    { value: 'MeetingMinutes', label: 'Ata' },
    { value: 'Note', label: 'Anotação' },
    { value: 'Other', label: 'Outro' },
  ] as const;

  protected readonly form = new FormGroup({
    type: new FormControl('Contact', { nonNullable: true, validators: [Validators.required] }),
    channel: new FormControl('', { nonNullable: true }),
    title: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    description: new FormControl('', { nonNullable: true }),
    occurredAt: new FormControl('', { nonNullable: true }),
  });

  protected readonly filters = new FormGroup({
    eventType: new FormControl('', { nonNullable: true }),
    channel: new FormControl('', { nonNullable: true }),
    from: new FormControl('', { nonNullable: true }),
    includeRelated: new FormControl(true, { nonNullable: true }),
  });

  protected readonly composerOpen = signal(false);

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['context'] && this.context?.entityId) {
      this.page.set(1);
      this.load();
    }
  }

  /**
   * Roll-up só faz sentido onde há o que somar.
   *
   * Um lead não tem contatos nem negócios pendurados nele; oferecer a opção ali seria um
   * controle que nunca muda o resultado.
   */
  protected supportsRollUp(): boolean {
    return this.context?.entityType === 'Company' || this.context?.entityType === 'Contact';
  }

  protected isOpportunity(): boolean {
    return this.context?.entityType === 'Opportunity';
  }

  protected kindOf(item: EntityTimelineItem): TimelineEventKind {
    return timelineEventKind(item.eventType);
  }

  protected kindLabel(item: EntityTimelineItem): string {
    return TIMELINE_KIND_LABELS[this.kindOf(item)];
  }

  protected kindGlyph(item: EntityTimelineItem): string {
    return TIMELINE_KIND_GLYPHS[this.kindOf(item)];
  }

  protected eventLabel(event?: string | null): string {
    return timelineEventLabel(event);
  }

  protected channelLabel(channel?: string | null): string {
    return timelineChannelLabel(channel);
  }

  protected actorLabel(item: EntityTimelineItem): string {
    // Sem ator é o sistema, e dizer "sistema" é diferente de deixar a linha sem autor:
    // a segunda leitura é que alguém fez e não sabemos quem.
    return item.actorName || item.actorEmail || 'Sistema';
  }

  protected activityLink(): readonly string[] {
    return ['/app/activities/new'];
  }

  protected activityQueryParams(): Record<string, string> {
    const key = `${this.context.entityType.toLowerCase()}Id`;
    return { [key]: this.context.entityId };
  }

  /**
   * O menu do DS nao emite `change` do DOM, entao o filtro avisa por aqui — antes era o
   * `(change)` no proprio <form> que capturava o evento borbulhando do <select>.
   */
  protected setEventType(value: string): void {
    this.filters.controls.eventType.setValue(value);
    this.applyFilters();
  }

  protected setChannel(value: string): void {
    this.filters.controls.channel.setValue(value);
    this.applyFilters();
  }

  protected applyFilters(): void {
    this.page.set(1);
    this.load();
  }

  protected clearFilters(): void {
    this.filters.reset({ eventType: '', channel: '', from: '', includeRelated: true });
    this.applyFilters();
  }

  protected toggleComposer(): void {
    this.composerOpen.update((open) => !open);
  }

  protected createEvent(): void {
    if (!this.isOpportunity() || !this.auth.can('timeline.write')) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.timeline
      .createOpportunityEvent(this.context.entityId, {
        type: value.type,
        channel: value.channel || null,
        title: value.title.trim(),
        description: value.description.trim() || null,
        occurredAt: value.occurredAt || null,
        metadata: null,
      })
      .pipe(
        catchError(() => {
          this.toasts.error(
            'Não foi possível registrar a interação',
            'Revise os dados e tente novamente.',
          );
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((created) => {
        if (!created) return;

        this.toasts.success('Interação registrada', 'O histórico foi atualizado.');
        this.form.reset({
          type: 'Contact',
          channel: '',
          title: '',
          description: '',
          occurredAt: '',
        });
        this.composerOpen.set(false);
        this.page.set(1);
        this.load();
      });
  }

  protected nextPage(): void {
    if (this.canGoNext()) {
      this.page.update((current) => current + 1);
      this.load();
    }
  }

  protected previousPage(): void {
    if (this.page() > 1) {
      this.page.update((current) => current - 1);
      this.load();
    }
  }

  protected canGoNext(): boolean {
    return this.page() * this.pageSize < this.total();
  }

  protected totalPages(): number {
    return Math.max(1, Math.ceil(this.total() / this.pageSize));
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    const filters = this.filters.getRawValue();

    this.timeline
      .list(this.context, {
        page: this.page(),
        pageSize: this.pageSize,
        eventType: filters.eventType,
        channel: filters.channel,
        from: filters.from ? new Date(filters.from).toISOString() : null,
        includeRelated: this.supportsRollUp() ? filters.includeRelated : true,
      })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a timeline.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => {
        this.items.set(page?.items ?? []);
        this.total.set(page?.total ?? 0);
      });
  }
}
