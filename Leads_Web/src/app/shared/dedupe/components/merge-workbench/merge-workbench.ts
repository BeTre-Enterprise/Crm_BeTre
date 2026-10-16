import { Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type { MergePreviewResult, MergeResult } from '@core/api/generated';
import { ToastService } from '@core/services/toast.service';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

import {
  dedupeEntityLabel,
  dedupeEntityRoute,
  type DedupeEntityType,
  type DedupeFieldStrategy,
  type DedupeRecord,
} from '../../models/dedupe.models';
import { DedupeMergeService } from '../../services/dedupe-merge.service';

/**
 * A mesa de trabalho do merge: comparar, escolher e executar.
 *
 * As três telas de detalhe tinham a mesma sequência escrita três vezes — carregar preview,
 * confirmar, tratar erro. Merge não tem desfazer, e uma tela que explica melhor que a outra
 * é uma tela em que se erra menos; isso não pode depender de por onde a pessoa entrou.
 *
 * Duas decisões que a versão anterior não oferecia:
 *
 * - **Quem sobrevive.** O registro aberto era sempre o vencedor. Quem percebia, no meio da
 *   comparação, que o outro era o bom precisava fechar, navegar até ele e começar de novo —
 *   e quem não percebia consolidava no registro errado, sem volta.
 * - **Qual valor fica.** A estratégia era fixa. Com dois telefones válidos, "o primeiro
 *   preenchido" é uma regra, não uma decisão: quem sabe qual é o atual é a pessoa.
 *
 * Toda escolha volta para a API: quem calcula o resultado do merge é quem executa o merge.
 */
@Component({
  selector: 'app-merge-workbench',
  imports: [OverlayHost],
  templateUrl: './merge-workbench.html',
  styleUrl: './merge-workbench.scss',
})
export class MergeWorkbench {
  private readonly merges = inject(DedupeMergeService);
  private readonly toasts = inject(ToastService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly entityType = input.required<DedupeEntityType>();

  /** O registro aberto na tela. Ponto de partida do vencedor, não uma sentença. */
  readonly currentId = input.required<string>();
  readonly candidate = input<DedupeRecord | null>(null);
  readonly canMerge = input(false);

  readonly cancelled = output<void>();
  readonly merged = output<MergeResult>();

  protected readonly preview = signal<MergePreviewResult | null>(null);
  protected readonly loadingPreview = signal(false);
  protected readonly merging = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly staleWarning = signal(false);
  protected readonly confirmation = signal('');

  /** Vencedor e perdedor atuais; a inversão troca os dois e recarrega o impacto. */
  protected readonly winnerId = signal('');
  protected readonly loserId = signal('');
  protected readonly strategies = signal<Record<string, DedupeFieldStrategy>>({});

  protected readonly open = computed(() => this.candidate() !== null);
  protected readonly swapped = computed(() => this.winnerId() !== this.currentId());

  protected readonly changing = computed(
    () => this.preview()?.fields.filter((field) => field.wouldChangeWinner) ?? [],
  );

  protected readonly relationships = computed(() =>
    Object.entries(this.preview()?.relationships ?? {})
      .filter(([, count]) => count > 0)
      .map(([kind, count]) => ({ kind: relationshipLabel(kind), count })),
  );

  /** Chamado pela tela ao escolher um candidato: começa com o registro aberto vencendo. */
  start(candidate: DedupeRecord): void {
    this.preview.set(null);
    this.errorMessage.set('');
    this.staleWarning.set(false);
    this.confirmation.set('');
    this.strategies.set({});
    this.winnerId.set(this.currentId());
    this.loserId.set(candidate.id);
    this.loadPreview();
  }

  protected swap(): void {
    const winner = this.winnerId();
    this.winnerId.set(this.loserId());
    this.loserId.set(winner);

    // A confirmação digitada vale para o que estava na tela: depois de inverter, o que
    // está na tela é outra operação.
    this.confirmation.set('');
    this.loadPreview();
  }

  protected chooseStrategy(field: string, strategy: DedupeFieldStrategy): void {
    this.strategies.update((current) => ({ ...current, [field]: strategy }));
    this.loadPreview();
  }

  protected strategyOf(field: string): DedupeFieldStrategy {
    return this.strategies()[field] ?? 'preferNonEmpty';
  }

  protected entityLabel(): string {
    return dedupeEntityLabel(this.entityType());
  }

  protected fieldLabel(field: string): string {
    return FIELD_LABELS[field] ?? field;
  }

  protected updateConfirmation(event: Event): void {
    this.confirmation.set((event.target as HTMLInputElement).value);
  }

  protected canConfirm(): boolean {
    const preview = this.preview();
    if (!preview || this.merging() || this.loadingPreview() || !this.canMerge()) return false;
    if (!preview.canMerge) return false;

    return this.confirmation().trim().toUpperCase() === 'MERGE';
  }

  protected cancel(): void {
    this.preview.set(null);
    this.cancelled.emit();
  }

  protected execute(): void {
    const preview = this.preview();
    if (!this.canConfirm() || !preview) return;

    this.merging.set(true);
    this.errorMessage.set('');

    this.merges
      .merge(
        this.entityType(),
        this.winnerId(),
        this.merges.buildConfirmedRequest(this.loserId(), preview.previewToken, this.strategies()),
      )
      .pipe(
        catchError((error: unknown) => {
          // 409 é o caso em que outra pessoa mexeu num dos registros depois do preview. Não
          // é falha: é a garantia funcionando. O que a tela mostra precisa voltar a ser
          // verdade antes de qualquer confirmação.
          if (isConflict(error)) {
            this.staleWarning.set(true);
            this.confirmation.set('');
            this.loadPreview();
            return of(null);
          }

          // Merge é transacional: nada aconteceu pela metade. Dizer isso evita que alguém
          // vá procurar um registro consolidado que continua inteiro.
          this.errorMessage.set(
            'O merge não foi executado. Nenhum registro foi consolidado; revise o impacto e tente de novo.',
          );
          return of(null);
        }),
        finalize(() => this.merging.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (!result) return;

        this.preview.set(null);
        this.merged.emit(result);
        this.toasts.success(
          'Registros consolidados',
          `O ${this.entityLabel()} duplicado saiu de circulação e o histórico dele passou para o registro que sobreviveu.`,
        );

        // Vai para o vencedor: continuar na tela do perdedor mostraria um registro que
        // acabou de sair de circulação, e a pessoa acharia que o merge não funcionou.
        void this.router.navigate(dedupeEntityRoute(this.entityType(), result.winnerId));
      });
  }

  private loadPreview(): void {
    const winnerId = this.winnerId();
    const loserId = this.loserId();
    if (!winnerId || !loserId) return;

    this.loadingPreview.set(true);
    this.errorMessage.set('');

    this.merges
      .preview(this.entityType(), winnerId, loserId, this.strategies())
      .pipe(
        catchError(() => {
          this.errorMessage.set(
            'Não foi possível calcular o impacto agora. Sem ele, não dá para confirmar.',
          );
          return of(null);
        }),
        finalize(() => this.loadingPreview.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((preview) => this.preview.set(preview));
  }
}

function isConflict(error: unknown): boolean {
  return (error as { status?: number } | null)?.status === 409;
}

const FIELD_LABELS: Readonly<Record<string, string>> = {
  name: 'Nome',
  email: 'E-mail',
  phone: 'Telefone',
  whatsApp: 'WhatsApp',
  company: 'Empresa',
  tradeName: 'Nome fantasia',
  cnpj: 'CNPJ',
  notes: 'Anotações',
};

function relationshipLabel(kind: string): string {
  const labels: Readonly<Record<string, string>> = {
    activities: 'atividades',
    contacts: 'contatos',
    opportunities: 'oportunidades',
    notes: 'anotações',
    attachments: 'arquivos',
    estimates: 'estimativas',
    proposals: 'propostas',
  };

  return labels[kind] ?? kind;
}
