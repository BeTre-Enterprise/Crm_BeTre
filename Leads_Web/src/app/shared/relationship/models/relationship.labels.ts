import type {
  CommunicationChannel,
  CommunicationDenialReason,
  CommunicationPurpose,
  CommunicationState,
  ImportantDateType,
} from '@core/api/generated';

/**
 * Os nomes que aparecem na tela.
 *
 * Ficam num lugar só porque o mesmo estado aparece no cartão do canal, no histórico e na
 * confirmação de opt-out. Três traduções soltas divergem: uma diz "Sem resposta", outra
 * "Nunca perguntado", e o usuário conclui que são coisas diferentes.
 */

export const IMPORTANT_DATE_TYPE_LABEL: Record<ImportantDateType, string> = {
  PersonBirthday: 'Aniversário',
  CompanyAnniversary: 'Aniversário da empresa',
  RelationshipStart: 'Início do relacionamento',
  Other: 'Outra data',
};

export const CHANNEL_LABEL: Record<CommunicationChannel, string> = {
  Email: 'E-mail',
  WhatsApp: 'WhatsApp',
};

export const PURPOSE_LABEL: Record<CommunicationPurpose, string> = {
  CommercialRelationship: 'Relacionamento comercial',
  Transactional: 'Transacional',
};

/**
 * O que cada finalidade quer dizer para quem não leu a LGPD.
 */
export const PURPOSE_HINT: Record<CommunicationPurpose, string> = {
  CommercialRelationship: 'Felicitações, novidades e follow-up. Precisa de permissão explícita.',
  Transactional: 'Resposta a algo que a pessoa pediu, como uma proposta ou uma senha.',
};

export const STATE_LABEL: Record<CommunicationState, string> = {
  Unknown: 'Sem resposta',
  OptIn: 'Autorizado',
  OptOut: 'Pediu para sair',
  Blocked: 'Bloqueado',
};

/**
 * O silêncio é o estado que mais engana. `Unknown` não é "pode mandar" nem "não pode
 * mandar" — é "ninguém perguntou", e a tela precisa dizer isso com todas as letras, senão
 * quem opera a campanha assume permissão que nunca existiu.
 */
export const STATE_HINT: Record<CommunicationState, string> = {
  Unknown: 'Ninguém perguntou ainda. Não vale como autorização.',
  OptIn: 'A pessoa autorizou, e há registro de quando e sob qual base.',
  OptOut: 'A pessoa pediu para sair. Só sai o que ela mesma solicitar.',
  Blocked: 'Nada sai por aqui, nem resposta a pedido dela.',
};

export const DENIAL_REASON_LABEL: Record<CommunicationDenialReason, string> = {
  None: 'Pode enviar',
  OptedOut: 'A pessoa pediu para sair',
  Blocked: 'A finalidade está bloqueada',
  NoConsent: 'Ninguém pediu autorização ainda',
  ChannelBlocked: 'O canal inteiro está bloqueado',
};

/** Os meses por extenso, para não obrigar ninguém a decorar que 08 é agosto. */
export const MONTHS: readonly { readonly value: number; readonly label: string }[] = [
  { value: 1, label: 'Janeiro' },
  { value: 2, label: 'Fevereiro' },
  { value: 3, label: 'Março' },
  { value: 4, label: 'Abril' },
  { value: 5, label: 'Maio' },
  { value: 6, label: 'Junho' },
  { value: 7, label: 'Julho' },
  { value: 8, label: 'Agosto' },
  { value: 9, label: 'Setembro' },
  { value: 10, label: 'Outubro' },
  { value: 11, label: 'Novembro' },
  { value: 12, label: 'Dezembro' },
];

/**
 * Quantos dias tem cada mês, no ano bissexto.
 *
 * Fevereiro aceita 29 de propósito: quem nasceu em 29/02 existe, e recusar a data seria o
 * sistema dizendo que a pessoa não faz aniversário. O servidor resolve qual dia vale nos
 * anos comuns — a tela só não pode impedir o cadastro.
 */
export const DAYS_IN_MONTH: readonly number[] = [31, 29, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

export function daysInMonth(month: number): number {
  return DAYS_IN_MONTH[month - 1] ?? 31;
}

/** Dia e mês legíveis, sem inventar um ano que a pessoa pode não ter informado. */
export function formatDayMonth(day: number, month: number): string {
  const monthLabel = MONTHS.find((entry) => entry.value === month)?.label ?? '';
  return `${String(day).padStart(2, '0')} de ${monthLabel.toLowerCase()}`;
}
