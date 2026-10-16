import type {
  ActivityDto,
  ActivityOutcome,
  ActivityPriority,
  ActivityRecurrence,
  ActivityStatus,
  ActivityType,
  ActivityUpsertRequest,
  MyAgendaFilter,
  MyAgendaItemDto,
  MyAgendaResponse,
} from '@core/api/generated';

export type {
  ActivityDto,
  ActivityOutcome,
  ActivityPriority,
  ActivityRecurrence,
  ActivityStatus,
  ActivityType,
  ActivityUpsertRequest,
  MyAgendaFilter,
  MyAgendaItemDto,
  MyAgendaResponse,
};

export interface PagedResult<T> {
  items?: T[];
  total?: number;
  page?: number;
  pageSize?: number;
}

/**
 * Recorte temporal pedido ao servidor.
 *
 * Antes o "atrasadas" era calculado sobre a página já carregada, o que fazia a contagem
 * descrever a amostra e não o problema: com vinte por página, uma carteira com sessenta
 * atrasadas anunciava dezoito.
 */
export type ActivityScope = 'Any' | 'Today' | 'Overdue' | 'Upcoming';

/**
 * As colunas que esta listagem realmente ordena.
 *
 * Lista em tempo de execucao, e nao so um tipo: a tela precisa comparar o que a URL
 * pediu contra o que existe, e um tipo nao sobrevive a compilacao para fazer essa
 * comparacao.
 */
export const ACTIVITY_SORT_COLUMNS = [
  'createdAt',
  'updatedAt',
  'type',
  'subject',
  'status',
  'occurredAt',
  'dueAt',
  'startAt',
  'priority',
  'completedAt',
] as const;

export type ActivitySortColumn = (typeof ACTIVITY_SORT_COLUMNS)[number];

export interface ActivityFilters {
  page?: number;
  pageSize?: number;
  type?: ActivityType | null;
  status?: ActivityStatus | null;
  priority?: ActivityPriority | null;
  outcome?: ActivityOutcome | null;
  scope?: ActivityScope;
  timeZone?: string | null;
  ownerId?: string | null;
  companyId?: string | null;
  contactId?: string | null;
  opportunityId?: string | null;
  leadId?: string | null;
  from?: string | null;
  to?: string | null;
  overdue?: boolean;
  sortBy?: ActivitySortColumn;
  sortDir?: 'asc' | 'desc';
}

export type ActivityPage = PagedResult<ActivityDto>;

export interface EntityLinkValue {
  leadId: string;
  companyId: string;
  contactId: string;
  opportunityId: string;
}

export const ACTIVITY_TYPE_OPTIONS: readonly { value: ActivityType; label: string }[] = [
  { value: 'Task', label: 'Tarefa' },
  { value: 'Call', label: 'Ligação' },
  { value: 'WhatsApp', label: 'WhatsApp' },
  { value: 'Email', label: 'E-mail' },
  { value: 'Meeting', label: 'Reunião' },
  { value: 'FollowUp', label: 'Follow-up' },
  { value: 'Reminder', label: 'Lembrete' },
  { value: 'Appointment', label: 'Compromisso' },
  { value: 'Message', label: 'Mensagem' },
  { value: 'Note', label: 'Nota' },
];

/**
 * Os tipos que exigem ao menos um vínculo.
 *
 * Espelha `ActivityTypeRules.RequiresContext` da API. A validação de verdade é do servidor;
 * repetir a regra aqui serve para avisar antes de enviar, e não para substituí-la.
 */
export const ACTIVITY_TYPES_REQUIRING_CONTEXT: readonly ActivityType[] = [
  'Call',
  'Email',
  'Meeting',
  'Message',
  'WhatsApp',
  'FollowUp',
  'Note',
];

export function activityTypeRequiresContext(type: ActivityType | null | undefined): boolean {
  return type ? ACTIVITY_TYPES_REQUIRING_CONTEXT.includes(type) : false;
}

export const ACTIVITY_PRIORITY_OPTIONS: readonly {
  value: ActivityPriority;
  label: string;
  /** Marca textual: a prioridade não pode depender só de cor para ser lida. */
  mark: string;
}[] = [
  { value: 'Low', label: 'Baixa', mark: '·' },
  { value: 'Normal', label: 'Normal', mark: '' },
  { value: 'High', label: 'Alta', mark: '!' },
  { value: 'Urgent', label: 'Urgente', mark: '!!' },
];

export const ACTIVITY_STATUS_OPTIONS: readonly { value: ActivityStatus; label: string }[] = [
  { value: 'Open', label: 'Aberta' },
  { value: 'InProgress', label: 'Em andamento' },
  { value: 'Done', label: 'Concluída' },
  { value: 'Cancelled', label: 'Cancelada' },
];

export const ACTIVITY_OUTCOME_OPTIONS: readonly {
  value: ActivityOutcome;
  label: string;
  hint: string;
}[] = [
  { value: 'Successful', label: 'Aconteceu como planejado', hint: 'Objetivo cumprido.' },
  { value: 'NoAnswer', label: 'Sem resposta', hint: 'Tentativa registrada, sem contato.' },
  { value: 'Rescheduled', label: 'Reagendada', hint: 'Terminou com uma nova data combinada.' },
  { value: 'Declined', label: 'Recusada', hint: 'Houve contato e a resposta foi não.' },
  {
    value: 'NotApplicable',
    label: 'Perdeu o propósito',
    hint: 'O assunto se resolveu por outro caminho.',
  },
];

export const ACTIVITY_RECURRENCE_OPTIONS: readonly {
  value: ActivityRecurrence;
  label: string;
}[] = [
  { value: 'None', label: 'Não se repete' },
  { value: 'Daily', label: 'Diária' },
  { value: 'Weekly', label: 'Semanal' },
  { value: 'Monthly', label: 'Mensal' },
];

/**
 * As visões da agenda.
 *
 * `today`, `upcoming` e `overdue` viram `scope` no servidor; `week` é um recorte de datas;
 * `list` é a visão livre, onde os filtros mandam.
 */
export type ActivityView = 'today' | 'upcoming' | 'overdue' | 'week' | 'list';

export const ACTIVITY_VIEW_OPTIONS: readonly {
  value: ActivityView;
  label: string;
  hint: string;
}[] = [
  { value: 'today', label: 'Hoje', hint: 'O que vence hoje' },
  { value: 'upcoming', label: 'Próximas', hint: 'Agendadas para depois de hoje' },
  { value: 'overdue', label: 'Atrasadas', hint: 'Venceram e continuam abertas' },
  { value: 'week', label: 'Semana', hint: 'Grade da semana' },
  { value: 'list', label: 'Lista', hint: 'Busca livre com filtros' },
];

export const AGENDA_FILTER_OPTIONS: readonly {
  value: MyAgendaFilter;
  label: string;
  hint: string;
}[] = [
  { value: 'All', label: 'Tudo', hint: 'Toda a agenda' },
  { value: 'Overdue', label: 'Atrasadas', hint: 'Vencidas e abertas' },
  { value: 'Today', label: 'Hoje', hint: 'Vencem hoje' },
  { value: 'Upcoming', label: 'Próximas', hint: 'Futuras abertas' },
  { value: 'Done', label: 'Concluídas', hint: 'Já finalizadas' },
];
