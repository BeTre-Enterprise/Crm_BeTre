import { Component, computed, input } from '@angular/core';

import { SEVERITY_GLYPH, SEVERITY_LABEL, severityLiveRole, type Severity } from '../severity';

/**
 * Mensagem contextual, ancorada no lugar onde o assunto está.
 *
 * Quando usar cada canal de feedback:
 * - **em linha (aqui)** — o assunto pertence a uma região da tela e o usuário precisa
 *   dele enquanto decide: um aviso sobre o registro aberto, o resultado de uma validação
 *   de negócio, uma explicação de por que uma ação está indisponível;
 * - **toast** — confirmação passageira de algo que já terminou e não exige ação;
 * - **diálogo** — a decisão precisa acontecer antes de qualquer outra coisa.
 *
 * Erro de campo **não** é nenhum dos três: pertence ao campo (`FormField`).
 */
@Component({
  selector: 'app-inline-message',
  templateUrl: './inline-message.html',
  styleUrl: './inline-message.scss',
})
export class InlineMessage {
  readonly severity = input<Severity>('info');
  readonly title = input<string | null>(null);
  readonly message = input<string | null>(null);

  protected readonly glyph = computed(() => SEVERITY_GLYPH[this.severity()]);
  protected readonly severityLabel = computed(() => SEVERITY_LABEL[this.severity()]);
  protected readonly liveRole = computed(() => severityLiveRole(this.severity()));
}
