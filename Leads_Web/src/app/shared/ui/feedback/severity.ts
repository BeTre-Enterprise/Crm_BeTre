/**
 * Vocabulário único de severidade do CRM.
 *
 * Toda comunicação de estado — pílula de status, mensagem em linha, toast, confirmação —
 * usa estes cinco níveis. Um sexto nível criado em uma feature vira, na prática, um sexto
 * significado que ninguém mais conhece.
 */
export type Severity = 'neutral' | 'info' | 'success' | 'warning' | 'danger';

/**
 * Glifo por severidade.
 *
 * **Cor nunca é o único sinal.** Quem não distingue as cores, quem está sob luz forte ou
 * quem imprimiu a tela precisa ler a severidade de outro jeito — o glifo cobre isso para
 * quem enxerga, e `severityLabel` cobre para leitores de tela.
 */
export const SEVERITY_GLYPH: Record<Severity, string> = {
  neutral: '•',
  info: 'i',
  success: '✓',
  warning: '!',
  danger: '×',
};

/** Texto lido por leitor de tela antes do conteúdo. */
export const SEVERITY_LABEL: Record<Severity, string> = {
  neutral: 'Informação',
  info: 'Informação',
  success: 'Sucesso',
  warning: 'Atenção',
  danger: 'Erro',
};

/**
 * `alert` interrompe a leitura; `status` espera a pausa natural.
 *
 * Atenção e erro pedem interrupção; sucesso e informação, não — anunciar cada confirmação
 * com prioridade máxima treina o usuário a ignorar o anúncio.
 */
export function severityLiveRole(severity: Severity): 'alert' | 'status' {
  return severity === 'danger' || severity === 'warning' ? 'alert' : 'status';
}
