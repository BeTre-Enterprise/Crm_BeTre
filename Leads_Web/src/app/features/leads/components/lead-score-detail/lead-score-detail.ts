import { Component, inject, input, signal } from '@angular/core';
import { catchError, finalize, of } from 'rxjs';

import type { LeadScoreExplanation } from '@core/api/generated';

import { LeadsService } from '../../services/leads.service';

/**
 * O score, aberto campo a campo.
 *
 * Um número sozinho é um palpite vestido de medição: quem discorda não tem o que
 * argumentar e quem concorda não sabe o que mudar. "78" não diz se o lead vale a ligação
 * de hoje; "20 de 20 pela origem, 0 de 25 por intenção" diz — e diz o que perguntar.
 *
 * A composição é carregada só quando alguém abre. A fila mostra dezenas de leads por
 * página, e explicar todos de antemão seria dezenas de requisições para responder uma
 * pergunta que quase ninguém faz sobre quase nenhum deles.
 */
@Component({
  selector: 'app-lead-score-detail',
  imports: [],
  templateUrl: './lead-score-detail.html',
  styleUrl: './lead-score-detail.scss',
})
export class LeadScoreDetail {
  private readonly leads = inject(LeadsService);

  readonly leadId = input.required<string>();
  readonly score = input<number>(0);

  protected readonly open = signal(false);
  protected readonly loading = signal(false);
  protected readonly failed = signal(false);
  protected readonly explanation = signal<LeadScoreExplanation | null>(null);

  protected toggle(): void {
    const next = !this.open();
    this.open.set(next);

    if (next && !this.explanation() && !this.loading()) {
      this.load();
    }
  }

  protected close(): void {
    this.open.set(false);
  }

  protected componentLabel(component: string): string {
    return COMPONENT_LABELS[component] ?? component;
  }

  private load(): void {
    this.loading.set(true);
    this.failed.set(false);

    this.leads
      .explainScore(this.leadId())
      .pipe(
        catchError(() => {
          // Falhar em silêncio devolveria um painel vazio, que se lê como "não há nada a
          // explicar" — o oposto do que aconteceu.
          this.failed.set(true);
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
      )
      .subscribe((result) => this.explanation.set(result));
  }
}

/**
 * A chave é estável para o backend e opaca para quem lê a fila. A tradução mora aqui
 * porque é decisão de apresentação; o peso de cada dimensão continua sendo do domínio.
 */
const COMPONENT_LABELS: Readonly<Record<string, string>> = {
  source: 'Origem',
  potential: 'Potencial',
  intent: 'Intenção',
  fit: 'Aderência',
  recency: 'Quão recente',
  interaction: 'Interação',
};
