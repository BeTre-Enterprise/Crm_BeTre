import type {
  AutomationRuleType,
  CommunicationChannel,
  CommunicationPurpose,
  CommunicationTemplateCategory,
  DeliveryFailureKind,
  DeliverySkipReason,
  DeliveryStatus,
  TemplateRenderFailure,
} from '@core/api/generated';

/**
 * Os nomes que aparecem na administração de comunicação.
 *
 * Num lugar só porque o mesmo estado aparece na lista, no cartão da regra e no painel de
 * execução. Três traduções soltas divergem, e o administrador conclui que são coisas
 * diferentes.
 */

export const TEMPLATE_CATEGORY_LABEL: Record<CommunicationTemplateCategory, string> = {
  PersonBirthday: 'Aniversário da pessoa',
  CompanyAnniversary: 'Aniversário da empresa',
  Relationship: 'Relacionamento',
  FollowUp: 'Follow-up',
  Other: 'Outra',
};

export const CHANNEL_LABEL: Record<CommunicationChannel, string> = {
  Email: 'E-mail',
  WhatsApp: 'WhatsApp',
};

export const PURPOSE_LABEL: Record<CommunicationPurpose, string> = {
  CommercialRelationship: 'Relacionamento comercial',
  Transactional: 'Transacional',
};

export const RULE_TYPE_LABEL: Record<AutomationRuleType, string> = {
  PersonBirthday: 'Aniversário da pessoa',
  CompanyAnniversary: 'Aniversário da empresa',
  RelationshipAnniversary: 'Aniversário de relacionamento',
};

/** De onde cada regra tira o público. Não há critério configurável — sai do tipo. */
export const RULE_TYPE_HINT: Record<AutomationRuleType, string> = {
  PersonBirthday: 'Alcança quem tem aniversário cadastrado, no dia.',
  CompanyAnniversary: 'Alcança o contato principal da conta, no aniversário dela.',
  RelationshipAnniversary: 'Alcança quem tem início de relacionamento cadastrado.',
};

export const DELIVERY_STATUS_LABEL: Record<DeliveryStatus, string> = {
  Pending: 'Aguardando',
  Sent: 'Enviado',
  Failed: 'Falhou',
  Skipped: 'Não enviado',
  Cancelled: 'Cancelado',
};

/**
 * `Skipped` aparece como "Não enviado", e não como falha.
 *
 * Pular é a decisão correta registrada: um opt-out respeitado não é um problema a investigar.
 * Chamá-lo de erro faria o painel parecer vermelho todo dia sem nada errado acontecendo, e o
 * caminho seguinte é o administrador parar de olhar.
 */
export const SKIP_REASON_LABEL: Record<DeliverySkipReason, string> = {
  None: '—',
  NotAllowed: 'A preferência do contato não permite',
  NoAddress: 'Contato sem endereço para o canal',
  TemplateInactive: 'O template saiu de circulação',
  RenderFailed: 'Faltou dado para preencher o texto',
  RuleInactive: 'A regra foi desligada antes do envio',
};

export const FAILURE_KIND_LABEL: Record<DeliveryFailureKind, string> = {
  None: '—',
  Transient: 'Falha temporária',
  Permanent: 'Recusa definitiva',
  Configuration: 'Configuração de envio',
};

export const RENDER_FAILURE_LABEL: Record<TemplateRenderFailure, string> = {
  None: '',
  MissingVariable: 'Faltou valor para estas variáveis',
  UnknownVariable: 'Estas variáveis não existem no template',
};

/**
 * As variáveis que a automação consegue preencher.
 *
 * Espelha `AutomationVariables` da API. Um template pode declarar o que quiser, mas ligar a
 * regra é recusado se ele usar algo fora desta lista — e mostrar a lista no editor evita que
 * o administrador descubra isso só na hora de ligar.
 */
export const AUTOMATION_VARIABLES: readonly { readonly name: string; readonly hint: string }[] = [
  { name: 'contato.nome', hint: 'Nome completo do contato' },
  { name: 'contato.primeiroNome', hint: 'Primeiro nome, para não soar como carta de cobrança' },
  { name: 'empresa.nome', hint: 'Nome da conta' },
];

/** As horas do dia, para o seletor da regra. */
export const HOURS: readonly { readonly value: string; readonly label: string }[] = Array.from(
  { length: 24 },
  (_, hour) => ({ value: String(hour), label: `${String(hour).padStart(2, '0')}:00` }),
);
