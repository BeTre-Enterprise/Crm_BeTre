import type { Params } from '@angular/router';

import type {
  WorkQueueItemDto,
  WorkQueueItemType,
  WorkQueueResponse,
  WorkQueueSeverity,
} from '@core/api/generated';

export type { WorkQueueItemDto, WorkQueueItemType, WorkQueueResponse, WorkQueueSeverity };

export interface DashboardFilters {
  readonly from?: string | null;
  readonly to?: string | null;
  readonly ownerId?: string | null;
}

export interface KpiItem {
  readonly label: string;
  readonly value: number | string;
  readonly description: string;
  readonly route?: string;
  readonly queryParams?: Params;
  readonly tone?: 'default' | 'success' | 'warning' | 'danger' | 'info';
  readonly sparkline?: readonly number[];
  readonly trend?: string;
}

export interface WorkQueueFilters {
  readonly page?: number;
  readonly pageSize?: number;
  readonly type?: WorkQueueItemType | null;
  readonly minSeverity?: WorkQueueSeverity | null;
  readonly ownerId?: string | null;
  readonly timeZone?: string | null;
}

/**
 * O rótulo de cada motivo, e a ação que resolve.
 *
 * O `reason` que a API manda explica **por que** o item está na fila. Aqui fica o que a tela
 * acrescenta: um nome curto para agrupar, e o verbo da ação primária — "Concluir", "Triar",
 * "Agendar". Um botão escrito "Abrir" não diz o que a pessoa vai fazer quando abrir.
 */
export const WORK_QUEUE_TYPE_LABELS: Readonly<
  Record<WorkQueueItemType, { readonly label: string; readonly action: string }>
> = {
  OverdueActivity: { label: 'Follow-up atrasado', action: 'Resolver' },
  ActivityDueToday: { label: 'Atividade de hoje', action: 'Abrir' },
  UntriagedLead: { label: 'Lead sem triagem', action: 'Triar' },
  StalledOpportunity: { label: 'Negócio parado', action: 'Retomar' },
  OpportunityWithoutNextStep: { label: 'Sem próximo passo', action: 'Agendar' },
  OpportunityCloseDateOverdue: { label: 'Fechamento vencido', action: 'Revisar' },
  ExpiredProposal: { label: 'Proposta vencida', action: 'Retomar' },
  ExpiringProposal: { label: 'Proposta vencendo', action: 'Cobrar' },
};

/**
 * A severidade como texto, não só como cor.
 *
 * A fila é lida no meio do dia e, muitas vezes, no celular. Uma tarja colorida sem palavra
 * ao lado não diz nada para quem não distingue vermelho de laranja.
 */
export const WORK_QUEUE_SEVERITY_LABELS: Readonly<Record<WorkQueueSeverity, string>> = {
  Critical: 'Crítico',
  High: 'Alto',
  Medium: 'Médio',
  Low: 'Baixo',
};

export const WORK_QUEUE_SEVERITY_OPTIONS: readonly {
  value: WorkQueueSeverity;
  label: string;
}[] = [
  { value: 'Critical', label: 'Só o crítico' },
  { value: 'High', label: 'Alto e acima' },
  { value: 'Medium', label: 'Médio e acima' },
];
