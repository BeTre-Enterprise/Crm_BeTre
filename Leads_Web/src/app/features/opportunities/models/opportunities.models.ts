import type {
  MarkOpportunityLostRequest,
  MarkOpportunityWonRequest,
  MoveOpportunityStageRequest,
  OpportunityBoardColumnDto,
  OpportunityBoardDto,
  OpportunityBoardSummaryDto,
  OpportunityBoardBreakdownDto,
  OpportunityBoardMetricsDto,
  OpportunityStageHistoryDto,
  OpportunityStatus,
  PagedOpportunityList,
  OpportunityBoardItemDto as GeneratedOpportunityBoardItemDto,
  OpportunityDto as GeneratedOpportunityDto,
  OpportunityUpsertRequest as GeneratedOpportunityUpsertRequest,
} from '@core/api/generated';

export type {
  MarkOpportunityLostRequest,
  MarkOpportunityWonRequest,
  MoveOpportunityStageRequest,
  OpportunityBoardColumnDto,
  OpportunityBoardDto,
  OpportunityBoardSummaryDto,
  OpportunityBoardBreakdownDto,
  OpportunityBoardMetricsDto,
  OpportunityStageHistoryDto,
  OpportunityStatus,
  PagedOpportunityList,
};

export type OpportunityRevenueRecurrence =
  | 'OneTime'
  | 'Daily'
  | 'Weekly'
  | 'Monthly'
  | 'Quarterly'
  | 'SemiAnnual'
  | 'Annual';

export interface OpportunityDto extends GeneratedOpportunityDto {
  categoryId?: string | null;
  categoryName?: string | null;
  revenueRecurrence?: OpportunityRevenueRecurrence;
}

export interface OpportunityBoardItemDto extends GeneratedOpportunityBoardItemDto {
  categoryId?: string | null;
  categoryName?: string | null;
  revenueRecurrence?: OpportunityRevenueRecurrence;
}

export interface OpportunityUpsertRequest extends GeneratedOpportunityUpsertRequest {
  categoryId?: string | null;
  revenueRecurrence: OpportunityRevenueRecurrence;
}

/**
 * O recorte que o board pede ao servidor.
 *
 * Espelha os parametros de `GET /opportunities/board`. Filtrar no cliente deixou de ser uma
 * opcao quando as colunas passaram a vir paginadas: o filtro esconderia cartoes que o
 * contador da coluna continua somando.
 */
export interface OpportunityBoardFilters {
  ownerId?: string | null;
  categoryId?: string | null;
  companyId?: string | null;
  mine?: boolean;
  closeDateFrom?: string | null;
  closeDateTo?: string | null;
  stalled?: boolean;
  withoutNextActivity?: boolean;
  closeDateOverdue?: boolean;
  minDaysInStage?: number | null;
  query?: string | null;
  columnLimit?: number;
  sortBy?: string | null;
  sortDir?: string | null;
}

export interface OpportunityStageDto {
  id: string;
  name: string;
  description?: string | null;
  sortOrder: number;
  isActive: boolean;
  createdAt?: string;
  updatedAt?: string | null;
}

export interface OpportunityCategoryDto {
  id: string;
  name: string;
  description?: string | null;
  isActive: boolean;
  createdAt?: string;
  updatedAt?: string | null;
}

export interface OpportunityCategoryRequest {
  name: string;
  description?: string | null;
  isActive?: boolean;
}

/**
 * As colunas que esta listagem realmente ordena.
 *
 * Lista em tempo de execucao, e nao so um tipo: a tela precisa comparar o que a URL
 * pediu contra o que existe, e um tipo nao sobrevive a compilacao para fazer essa
 * comparacao.
 */
export const OPPORTUNITY_SORT_COLUMNS = [
  'createdAt',
  'updatedAt',
  'title',
  'company',
  'stage',
  'status',
  'expectedValue',
  'probability',
  'expectedCloseDate',
] as const;

export type OpportunitySortColumn = (typeof OPPORTUNITY_SORT_COLUMNS)[number];

export interface OpportunityFilters {
  page?: number;
  pageSize?: number;
  status?: OpportunityStatus | null;
  stageId?: string | null;
  companyId?: string | null;
  primaryContactId?: string | null;
  ownerId?: string | null;
  categoryId?: string | null;
  from?: string | null;
  to?: string | null;
  query?: string | null;
  sortBy?: OpportunitySortColumn;
  sortDir?: 'asc' | 'desc';
}

export type OpportunityPage = PagedOpportunityList;
