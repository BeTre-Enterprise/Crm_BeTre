export type ProposalStatus = 'Draft' | 'Sent' | 'Accepted' | 'Rejected' | 'Expired' | 'Cancelled';

/**
 * O que o item é, comercialmente.
 *
 * Até a Issue #62 tudo era quantidade × preço: uma mensalidade, uma taxa de setup e um piloto
 * sem cobrança viravam a mesma coisa no documento — e representar uma contrapartida exigia
 * inventar um valor, normalmente zero, que o cliente lê como "de graça".
 */
export type ProposalItemNature = 'OneTime' | 'Recurring' | 'NonFinancial';

export type ProposalRecurrenceFrequency =
  | 'Daily'
  | 'Weekly'
  | 'Monthly'
  | 'Quarterly'
  | 'SemiAnnual'
  | 'Annual';

/** O que a empresa recebe em troca no item sem cobrança. */
export type NonFinancialConsideration =
  | 'Case'
  | 'Testimonial'
  | 'Referral'
  | 'Partnership'
  | 'MarketAccess'
  | 'Validation'
  | 'Other';

export interface PagedResult<T> {
  items?: readonly T[];
  total?: number;
  page?: number;
  pageSize?: number;
}

export interface ProposalFilters {
  page?: number;
  pageSize?: number;
  opportunityId?: string | null;
  status?: ProposalStatus | '' | null;
  sortBy?: string | null;
  sortDir?: 'asc' | 'desc' | null;
}

export interface ProposalItemDto {
  id?: string;
  serviceCatalogItemId?: string | null;
  serviceCatalogItemName?: string | null;
  title?: string;
  description?: string | null;
  quantity?: number;
  unitPrice?: number;
  /** Um ciclo no recorrente; o valor cheio no único; zero no não financeiro. */
  total?: number;
  nature?: ProposalItemNature;
  serviceCatalogCode?: string | null;
  recurrenceFrequency?: ProposalRecurrenceFrequency | null;
  recurrenceInterval?: number | null;
  recurrenceStartAt?: string | null;
  recurrenceEndAt?: string | null;
  recurrenceCycleCount?: number | null;
  isIndefinite?: boolean;
  consideration?: NonFinancialConsideration | null;
}

export interface ProposalDto {
  id?: string;
  opportunityId?: string;
  opportunityTitle?: string | null;
  companyName?: string | null;
  ownerUserId?: string | null;
  version?: number;
  status?: ProposalStatus;
  validUntil?: string | null;
  sentAt?: string | null;
  acceptedAt?: string | null;
  rejectedAt?: string | null;
  rejectedReason?: string | null;
  notes?: string | null;
  totalCost?: number;
  currency?: string;
  markupPercent?: number;
  grossPrice?: number;
  discountAmount?: number;
  discountDescription?: string | null;
  adjustmentAmount?: number;
  adjustmentDescription?: string | null;
  showItemUnitPrices?: boolean;
  showItemTotals?: boolean;
  showMarkup?: boolean;
  showInternalCosts?: boolean;
  returnedToDraftAt?: string | null;
  returnToDraftReason?: string | null;
  cancelledAt?: string | null;
  cancelReason?: string | null;
  isDeleted?: boolean;
  deletedAt?: string | null;
  deleteReason?: string | null;
  /** O status que vale hoje, com o vencimento aplicado. `status` é o que está gravado. */
  effectiveStatus?: ProposalStatus;
  isExpired?: boolean;
  finalPrice?: number;
  total?: number;
  createdAt?: string;
  updatedAt?: string | null;
  rowVersion?: string | number[] | null;
}

export interface ProposalDetailsDto extends ProposalDto {
  items?: readonly ProposalItemDto[];
  sections?: readonly ProposalSectionDto[];
}

export interface ProposalSectionDto {
  id?: string;
  title?: string;
  content?: string;
  type?: 'Text' | 'List' | 'Table';
  sortOrder?: number;
  isActive?: boolean;
}

export interface ProposalItemRequest {
  serviceCatalogItemId?: string | null;
  title: string;
  description?: string | null;
  quantity: number;
  unitPrice: number;
  /** Ausente significa `OneTime` — é o que todo item era antes da Issue #62. */
  nature?: ProposalItemNature | null;
  recurrenceFrequency?: ProposalRecurrenceFrequency | null;
  recurrenceInterval?: number | null;
  recurrenceStartAt?: string | null;
  recurrenceEndAt?: string | null;
  recurrenceCycleCount?: number | null;
  consideration?: NonFinancialConsideration | null;
}

export interface ProposalUpsertRequest {
  validUntil?: string | null;
  notes?: string | null;
  items?: readonly ProposalItemRequest[] | null;
  currency?: string | null;
  markupPercent?: number | null;
  discountAmount?: number | null;
  discountDescription?: string | null;
  adjustmentAmount?: number | null;
  adjustmentDescription?: string | null;
  showItemUnitPrices?: boolean;
  showItemTotals?: boolean;
  showMarkup?: boolean;
  showInternalCosts?: boolean;
  rowVersion?: string | number[] | null;
  sections?: readonly ProposalSectionRequest[] | null;
}

export interface ProposalSectionRequest {
  title: string;
  content: string;
  type: 'Text' | 'List' | 'Table' | 'RichText';
  sortOrder: number;
  isActive: boolean;
}

export interface ProposalSendRequest {
  sendEmail: boolean;
  recipients?: readonly string[] | null;
}

/**
 * Uma versão do negócio, em resumo.
 *
 * Número, situação, valor e as datas de cada passo — o que a linha do tempo precisa para ser
 * desenhada. Itens, seções e textos ficam de fora: buscar o documento inteiro de cada versão
 * para desenhar uma linha do tempo faria a tela baixar tudo várias vezes.
 */
export interface ProposalVersionSummaryDto {
  id?: string;
  version?: number;
  status?: string;
  /** O status que vale hoje, com o vencimento aplicado. */
  effectiveStatus?: string;
  finalPrice?: number;
  currency?: string;
  validUntil?: string | null;
  sentAt?: string | null;
  acceptedAt?: string | null;
  rejectedAt?: string | null;
  rejectedReason?: string | null;
  cancelledAt?: string | null;
  cancelReason?: string | null;
  derivedFromProposalId?: string | null;
  revisionReason?: string | null;
  createdAt?: string;
}

/** A condição comercial aceita, congelada no aceite. Somente leitura. */
export interface CommercialAgreementDto {
  id?: string;
  proposalId?: string;
  versionNumber?: number;
  companyName?: string;
  ownerName?: string | null;
  currency?: string;
  finalPrice?: number;
  oneTimeTotal?: number;
  recurringTotalPerCycle?: number;
  acceptedAt?: string;
  acceptanceMethod?: string;
  acceptanceContext?: string | null;
  legalDocumentAttachmentId?: string | null;
}

/** Os impedimentos que a API devolve quando a exclusão definitiva é recusada. */
export interface ProposalHardDeleteRefusalDto {
  proposalId?: string;
  blockers?: readonly string[];
  alternative?: string;
}

export interface ProposalRejectRequest {
  reason: string;
  markOpportunityAsLost?: boolean;
}

export interface ProposalFromEstimateRequest {
  estimateId: string;
}

export interface ServiceCatalogOption {
  id?: string;
  name?: string;
  code?: string | null;
  category?: string;
  isActive?: boolean;
}

export function proposalCode(proposal: Pick<ProposalDto, 'version'>): string {
  // The DTO has no stable proposal number. Version is deterministic; never derive display code from GUIDs.
  return proposal.version ? `PROP-v${proposal.version}` : 'PROP';
}
