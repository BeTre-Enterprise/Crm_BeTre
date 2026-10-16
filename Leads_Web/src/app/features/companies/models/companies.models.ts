import type {
  AttachmentMetadataCreateRequest,
  AttachmentMetadataDto,
  CompanyUpsertRequest,
  DuplicateCandidateDto,
  MergeRequest,
  NoteCreateRequest,
  NoteDto,
  OpportunityDto,
  PagedAttachmentMetadata,
  PagedNotes,
  PagedOpportunityList,
  PagedTimelineItems,
  TimelineItem,
} from '@core/api/generated';

export interface CompanyDto {
  id?: string;
  name?: string;
  tradeName?: string | null;
  cnpj?: string | null;
  website?: string | null;
  industry?: string | null;
  sizeRange?: string | null;
  notes?: string | null;
  ownerUserId?: string | null;
  createdAt?: string;
  updatedAt?: string | null;
  isArchived?: boolean;
  rowVersion?: string | null;
}

export interface ContactDto {
  id?: string;
  companyId?: string;
  name?: string;
  email?: string | null;
  phone?: string | null;
  whatsApp?: string | null;
  title?: string | null;
  isPrimary?: boolean;
  notes?: string | null;
  ownerUserId?: string | null;
  createdAt?: string;
  updatedAt?: string | null;
  rowVersion?: string | null;
}

export interface PagedResult<T> {
  items?: T[];
  total?: number;
  page?: number;
  pageSize?: number;
}

/**
 * As colunas que a listagem de empresas realmente ordena.
 *
 * Lista em tempo de execução, e não só um tipo: a tela precisa comparar o que a URL pediu
 * contra o que existe, e um tipo não sobrevive à compilação para fazer essa comparação.
 */
export const COMPANY_SORT_COLUMNS = [
  'createdAt',
  'updatedAt',
  'name',
  'tradeName',
  'cnpj',
  'industry',
  'sizeRange',
  'ownerUserId',
  'isArchived',
] as const;

export type CompanySortColumn = (typeof COMPANY_SORT_COLUMNS)[number];

export interface CompanyFilters {
  page?: number;
  pageSize?: number;
  query?: string | null;
  ownerId?: string | null;
  isArchived?: boolean | null;
  sortBy?: CompanySortColumn;
  sortDir?: 'asc' | 'desc';
}

export type CompanyPage = PagedResult<CompanyDto>;
export type ContactPage = PagedResult<ContactDto>;

export type {
  AttachmentMetadataCreateRequest,
  AttachmentMetadataDto,
  CompanyUpsertRequest,
  DuplicateCandidateDto,
  MergeRequest,
  NoteCreateRequest,
  NoteDto,
  OpportunityDto,
  PagedAttachmentMetadata,
  PagedNotes,
  PagedOpportunityList,
  PagedTimelineItems,
  TimelineItem,
};

export const COMPANY_ARCHIVE_OPTIONS = [
  { value: '', label: 'Ativas' },
  { value: 'all', label: 'Todas' },
  { value: 'archived', label: 'Arquivadas' },
] as const;
