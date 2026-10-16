import type { StatusPillTone } from '@shared/ui/status-pill/status-pill';

import type { ProposalStatus } from './proposals.models';

/**
 * Como o status de uma proposta é apresentado.
 *
 * Fica aqui, e não dentro do badge, porque a lista também precisa do rótulo: ela permite
 * buscar por "Aceita" ou "Expirada". Enquanto essa tradução estava duplicada entre o badge
 * e a lista, os dois já haviam divergido no caso sem status.
 */
export function proposalStatusLabel(status: ProposalStatus | string | null | undefined): string {
  switch (status) {
    case 'Draft':
      return 'Rascunho';
    case 'Sent':
      return 'Enviada';
    case 'Accepted':
      return 'Aceita';
    case 'Rejected':
      return 'Rejeitada';
    case 'Expired':
      return 'Expirada';
    case 'Cancelled':
      return 'Cancelada';
    default:
      return 'Sem status';
  }
}

export function proposalStatusTone(
  status: ProposalStatus | string | null | undefined,
): StatusPillTone {
  if (status === 'Accepted') return 'success';
  if (status === 'Sent') return 'info';
  if (status === 'Rejected' || status === 'Expired') return 'danger';
  // Cancelada é decisão nossa, não recusa do cliente: fica neutra, e não em tom de perda.
  if (status === 'Cancelled') return 'muted';
  return 'muted';
}
