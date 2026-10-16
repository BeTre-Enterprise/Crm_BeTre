import type { EntityTimelineItem } from './entity-context.model';

/**
 * O que a timeline conta, em três naturezas.
 *
 * Um fato que o sistema constatou, uma interação que alguém registrou e um documento que
 * entrou no relacionamento pedem leituras diferentes: o primeiro é contexto, o segundo é
 * trabalho e o terceiro é material. Mostrar os três com a mesma cara transforma a página em
 * uma pilha de cartões onde nada se destaca — e o que se procura ali é justamente o que se
 * destaca.
 */
export type TimelineEventKind = 'fact' | 'interaction' | 'document';

const INTERACTION_TYPES = new Set([
  'Contact',
  'Message',
  'Meeting',
  'MeetingMinutes',
  'Note',
  'StageChange',
  'Other',
  'ActivityCreated',
  'ActivityCompleted',
  'ActivityCancelled',
  'ActivityUpdated',
]);

const DOCUMENT_TYPES = new Set([
  'Attachment',
  'Proposal',
  'ProposalCreated',
  'ProposalCreatedFromEstimate',
  'ProposalUpdated',
  'ProposalSent',
  'ProposalAccepted',
  'ProposalRejected',
  'EstimateCreated',
  'EstimateUpdated',
  'EstimateApproved',
  'EstimateCloned',
  'EstimateRemoved',
]);

export function timelineEventKind(eventType: string | null | undefined): TimelineEventKind {
  const type = eventType ?? '';
  if (DOCUMENT_TYPES.has(type)) return 'document';
  if (INTERACTION_TYPES.has(type)) return 'interaction';

  // O resto é o que o sistema constatou sozinho: criado, atribuído, convertido, ganho.
  return 'fact';
}

export const TIMELINE_KIND_LABELS: Readonly<Record<TimelineEventKind, string>> = {
  fact: 'Registro do sistema',
  interaction: 'Interação',
  document: 'Documento',
};

/**
 * O glifo de cada natureza.
 *
 * Cor não pode ser o único sinal — e três tons de cinza também não são sinal nenhum.
 */
export const TIMELINE_KIND_GLYPHS: Readonly<Record<TimelineEventKind, string>> = {
  fact: '◆',
  interaction: '●',
  document: '▣',
};

const EVENT_LABELS: Readonly<Record<string, string>> = {
  LeadCreated: 'Lead criado',
  LeadAssigned: 'Responsável alterado',
  LeadProcessed: 'Lead processado',
  LeadDiscarded: 'Lead descartado',
  LeadConverted: 'Lead convertido',
  LeadPriorityChanged: 'Prioridade alterada',
  LeadMerged: 'Leads unificados',
  CompanyCreated: 'Empresa criada',
  CompanyUpdated: 'Empresa atualizada',
  CompanyArchived: 'Empresa arquivada',
  CompanyUnarchived: 'Empresa reativada',
  CompanyMerged: 'Empresas unificadas',
  ContactCreated: 'Contato criado',
  ContactUpdated: 'Contato atualizado',
  ContactRemoved: 'Contato removido',
  ContactMerged: 'Contatos unificados',
  OpportunityCreated: 'Oportunidade criada',
  OpportunityUpdated: 'Oportunidade atualizada',
  OpportunityStageChanged: 'Mudança de etapa',
  OpportunityValueChanged: 'Valor alterado',
  OpportunityOwnerChanged: 'Responsável alterado',
  OpportunityWon: 'Oportunidade ganha',
  OpportunityLost: 'Oportunidade perdida',
  OpportunityReopened: 'Oportunidade reaberta',
  OpportunityRemoved: 'Oportunidade removida',
  ActivityCreated: 'Atividade registrada',
  ActivityCompleted: 'Atividade concluída',
  ActivityUpdated: 'Atividade atualizada',
  ActivityCancelled: 'Atividade cancelada',
  EstimateCreated: 'Estimativa criada',
  EstimateUpdated: 'Estimativa atualizada',
  EstimateApproved: 'Estimativa aprovada',
  EstimateCloned: 'Estimativa clonada',
  EstimateRemoved: 'Estimativa removida',
  ProposalCreated: 'Proposta criada',
  ProposalCreatedFromEstimate: 'Proposta criada de estimativa',
  ProposalUpdated: 'Proposta atualizada',
  ProposalSent: 'Proposta enviada',
  ProposalAccepted: 'Proposta aceita',
  ProposalRejected: 'Proposta rejeitada',
  Contact: 'Contato',
  Message: 'Mensagem',
  Meeting: 'Reunião',
  MeetingMinutes: 'Ata',
  Proposal: 'Proposta',
  Attachment: 'Anexo',
  Note: 'Anotação',
  StageChange: 'Mudança de etapa',
  Other: 'Outro',
};

export function timelineEventLabel(eventType: string | null | undefined): string {
  const type = eventType ?? '';
  // Tipo desconhecido ainda vira frase legível: `OpportunityValueChanged` sem tradução é
  // melhor como "Opportunity Value Changed" do que como palavra colada.
  return EVENT_LABELS[type] ?? (type.replace(/([a-z])([A-Z])/g, '$1 $2') || 'Evento');
}

const CHANNEL_LABELS: Readonly<Record<string, string>> = {
  WhatsApp: 'WhatsApp',
  Email: 'E-mail',
  Phone: 'Ligação',
  Meeting: 'Reunião',
  InPerson: 'Presencial',
  Other: 'Outro',
};

export function timelineChannelLabel(channel: string | null | undefined): string {
  return channel ? (CHANNEL_LABELS[channel] ?? channel) : '';
}

export interface TimelineGroup {
  readonly key: string;
  readonly label: string;
  readonly items: readonly EntityTimelineItem[];
}

/**
 * Agrupa por proximidade, e não por data exata.
 *
 * Uma lista de trinta linhas com trinta datas obriga a pessoa a fazer a conta de quanto
 * tempo faz. "Hoje", "Esta semana" e "Junho de 2026" já respondem — e o cabeçalho é onde a
 * leitura para quando alguém procura "o que aconteceu depois da reunião".
 */
export function groupTimelineByPeriod(
  items: readonly EntityTimelineItem[],
  now = new Date(),
): readonly TimelineGroup[] {
  const groups: TimelineGroup[] = [];

  for (const item of items) {
    const label = periodLabel(item.occurredAt, now);
    const last = groups[groups.length - 1];

    if (last && last.key === label) {
      (last.items as EntityTimelineItem[]).push(item);
      continue;
    }

    groups.push({ key: label, label, items: [item] });
  }

  return groups;
}

function periodLabel(occurredAt: string | null | undefined, now: Date): string {
  if (!occurredAt) return 'Sem data';

  const moment = new Date(occurredAt);
  if (Number.isNaN(moment.getTime())) return 'Sem data';

  const days = Math.floor(
    (new Date(now.getFullYear(), now.getMonth(), now.getDate()).getTime() -
      new Date(moment.getFullYear(), moment.getMonth(), moment.getDate()).getTime()) /
      86_400_000,
  );

  if (days <= 0) return 'Hoje';
  if (days === 1) return 'Ontem';
  if (days < 7) return 'Esta semana';
  if (days < 30) return 'Este mês';

  return moment.toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' });
}
