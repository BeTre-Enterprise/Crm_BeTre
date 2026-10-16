export type ServiceCatalogCategory = 'Software' | 'DataBI' | 'Automation';

export type ServiceCatalogDefaultUnit = 'Hour' | 'Fixed';

export interface PagedResult<T> {
  items?: readonly T[];
  total?: number;
  page?: number;
  pageSize?: number;
}

export interface ServiceCatalogFilters {
  page?: number;
  pageSize?: number;
  query?: string | null;
  category?: ServiceCatalogCategory | null;
  isActive?: boolean | null;
  sortBy?: string | null;
  sortDir?: string | null;
}

export interface ServiceCatalogItemDto {
  id?: string;
  code?: string;
  name?: string;
  category?: ServiceCatalogCategory;
  description?: string | null;
  defaultUnit?: ServiceCatalogDefaultUnit;
  isActive?: boolean;
  tags?: string | null;
  createdAt?: string;
  updatedAt?: string | null;
}

export interface ServiceCatalogUpsertRequest {
  code: string;
  name: string;
  category: ServiceCatalogCategory;
  description?: string | null;
  defaultUnit: ServiceCatalogDefaultUnit;
  tags?: string | null;
}

export const SERVICE_CATALOG_CATEGORIES: readonly ServiceCatalogCategory[] = [
  'Software',
  'DataBI',
  'Automation',
];

export const SERVICE_CATALOG_UNITS: readonly ServiceCatalogDefaultUnit[] = ['Hour', 'Fixed'];

export function serviceCatalogCategoryLabel(
  category: ServiceCatalogCategory | null | undefined,
): string {
  switch (category) {
    case 'Software':
      return 'Software sob medida';
    case 'DataBI':
      return 'Dados e BI';
    case 'Automation':
      return 'Automações';
    default:
      return '-';
  }
}

export function serviceCatalogUnitLabel(
  unit: ServiceCatalogDefaultUnit | null | undefined,
): string {
  switch (unit) {
    case 'Hour':
      return 'Por hora';
    case 'Fixed':
      return 'Projeto fechado';
    default:
      return '-';
  }
}
