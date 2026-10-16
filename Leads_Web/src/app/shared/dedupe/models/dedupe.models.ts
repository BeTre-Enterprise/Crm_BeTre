import type {
  DuplicateAction,
  DuplicateCandidateDto,
  DuplicateConfidence,
  MergeRequest,
} from '@core/api/generated';

export type DedupeEntityType = 'Lead' | 'Company' | 'Contact';

/**
 * Um candidato a duplicado, como a API realmente devolve.
 *
 * A versão anterior desta interface descrevia `matchedBy`, `score`, `email`, `phone` e
 * `metadata` — campos que a API **nunca** enviou. O efeito não era um erro: era a tela
 * mostrando "Sem score" e "Possível duplicidade operacional" para todo candidato, sempre,
 * porque tudo vinha `undefined`. Ninguém percebe um campo vazio que nunca esteve cheio.
 */
export type DedupeRecord = DuplicateCandidateDto;

/**
 * As estrategias que a API aceita por campo, tipadas pelo proprio contrato.
 *
 * Declarar `string` aqui deixaria "winer" passar pela compilacao e falhar em producao,
 * onde o custo de um merge errado nao tem desfazer.
 */
export type DedupeFieldStrategy = NonNullable<MergeRequest['fieldStrategy']>[string];

export type DedupeFieldStrategies = Readonly<Record<string, DedupeFieldStrategy>>;

export const DEFAULT_DEDUPE_MERGE_FIELD_STRATEGY = {
  name: 'preferNonEmpty',
  email: 'preferNonEmpty',
  phone: 'preferNonEmpty',
} as const;

export function dedupeTitle(record: DedupeRecord | null | undefined): string {
  return record?.displayName || record?.id || 'Registro';
}

/**
 * O peso de cada sinal, na língua de quem lê.
 *
 * A API devolve a chave estável (`cnpj`, `email_company`, `name_tradeName`); mostrar a chave
 * crua transfere para o usuário a tradução que o sistema já sabe fazer.
 */
const SIGNAL_LABELS: Readonly<Record<string, string>> = {
  cnpj: 'Mesmo CNPJ',
  email_company: 'Mesmo e-mail nesta empresa',
  email: 'Mesmo e-mail',
  domain: 'Mesmo domínio',
  phone: 'Mesmo telefone',
  whatsApp: 'Mesmo WhatsApp',
  phone_whatsApp: 'Telefone de um é o WhatsApp do outro',
  whatsApp_phone: 'WhatsApp de um é o telefone do outro',
  name_company: 'Mesmo nome na mesma empresa',
  name_tradeName: 'Razão social bate com o nome fantasia',
  tradeName_name: 'Nome fantasia bate com a razão social',
  tradeName: 'Mesmo nome fantasia',
  name: 'Mesmo nome',
};

export function dedupeSignalLabel(signal: string): string {
  return SIGNAL_LABELS[signal] ?? signal;
}

export function dedupeSignalLabels(record: DedupeRecord | null | undefined): readonly string[] {
  return (record?.matchReasons ?? []).map(dedupeSignalLabel);
}

/**
 * Confiança em texto, e o tom que ela merece na tela.
 *
 * `Exact` e o resto precisam ser visualmente diferentes: um CNPJ repetido e dois nomes
 * parecidos exigem decisões diferentes, e mostrá-los iguais devolve ao usuário o trabalho
 * de classificação que o backend já fez.
 */
const CONFIDENCE_LABELS: Readonly<Record<DuplicateConfidence, string>> = {
  None: 'Sem sinais',
  Low: 'Coincidência fraca',
  Medium: 'Provável duplicado',
  High: 'Muito provável',
  Exact: 'Mesmo registro',
};

export function dedupeConfidenceLabel(confidence: DuplicateConfidence | undefined): string {
  return confidence ? CONFIDENCE_LABELS[confidence] : CONFIDENCE_LABELS.Low;
}

export type DedupeTone = 'danger' | 'warning' | 'neutral';

export function dedupeConfidenceTone(confidence: DuplicateConfidence | undefined): DedupeTone {
  if (confidence === 'Exact') return 'danger';
  if (confidence === 'High' || confidence === 'Medium') return 'warning';
  return 'neutral';
}

/** Identidade forte: o registro não deve ser criado, e sim aberto ou vinculado. */
export function dedupeBlocks(action: DuplicateAction | undefined): boolean {
  return action === 'Block';
}

export function dedupeEntityLabel(type: DedupeEntityType): string {
  const labels: Record<DedupeEntityType, string> = {
    Lead: 'lead',
    Company: 'empresa',
    Contact: 'contato',
  };

  return labels[type];
}

export function dedupeEntityRoute(type: DedupeEntityType, id: string): readonly string[] {
  const routes: Record<DedupeEntityType, string> = {
    Lead: '/app/leads',
    Company: '/app/companies',
    Contact: '/app/contacts',
  };

  return [routes[type], id];
}
