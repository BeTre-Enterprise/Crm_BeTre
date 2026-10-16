import type {
  ContactUpsertRequest,
  DuplicateCandidateDto,
  MergeRequest,
  MergeResult,
} from '@core/api/generated';

export interface ContactDto {
  id?: string;
  companyId?: string;
  companyName?: string | null;
  name?: string;
  email?: string | null;
  additionalEmails?: readonly string[];
  phone?: string | null;
  whatsApp?: string | null;
  title?: string | null;
  isPrimary?: boolean;
  notes?: string | null;
  ownerUserId?: string | null;
  ownerName?: string | null;
  ownerEmail?: string | null;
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
 * As colunas que esta listagem realmente ordena.
 *
 * Lista em tempo de execucao, e nao so um tipo: a tela precisa comparar o que a URL
 * pediu contra o que existe, e um tipo nao sobrevive a compilacao para fazer essa
 * comparacao.
 */
export const CONTACT_SORT_COLUMNS = [
  'createdAt',
  'updatedAt',
  'name',
  'email',
  'phone',
  'whatsApp',
  'title',
  'companyId',
  'ownerUserId',
  'isPrimary',
] as const;

export type ContactSortColumn = (typeof CONTACT_SORT_COLUMNS)[number];

export interface ContactFilters {
  page?: number;
  pageSize?: number;
  query?: string | null;
  companyId?: string | null;
  ownerId?: string | null;
  sortBy?: ContactSortColumn;
  sortDir?: 'asc' | 'desc';
}

export type ContactPage = PagedResult<ContactDto>;
export type { ContactUpsertRequest, DuplicateCandidateDto, MergeRequest, MergeResult };
