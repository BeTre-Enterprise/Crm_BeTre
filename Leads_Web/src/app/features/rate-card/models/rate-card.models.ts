export interface PagedResult<T> {
  items?: readonly T[];
  total?: number;
  page?: number;
  pageSize?: number;
}

export interface LaborRoleFilters {
  page?: number;
  pageSize?: number;
  query?: string | null;
  isActive?: boolean | null;
  sortBy?: string | null;
  sortDir?: string | null;
}

export interface LaborRoleDto {
  id: string;
  name: string;
  level?: string | null;
  description?: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export interface LaborRoleUpsertRequest {
  name: string;
  level?: string | null;
  description?: string | null;
}

export interface RateCardFilters {
  page?: number;
  pageSize?: number;
  laborRoleId?: string | null;
  currency?: string | null;
  referenceDate?: string | null;
  sortBy?: string | null;
  sortDir?: string | null;
}

export interface RateCardUpsertRequest {
  laborRoleId: string;
  hourlyRate: number;
  currency?: string | null;
  validFrom: string;
  validTo?: string | null;
  notes?: string | null;
}

/** Encerramento de vigência. `validTo` nulo significa "para de valer agora". */
export interface RateCardCloseRequest {
  validTo?: string | null;
  notes?: string | null;
}

export interface RateCardRateDto {
  id: string;
  laborRoleId: string;
  laborRoleName?: string | null;
  hourlyRate: number;
  currency: string;
  validFrom: string;
  validTo?: string | null;
  notes?: string | null;
  createdAt: string;
}

export type RateCardStatus = 'current' | 'future' | 'expired';

export function rateCardStatus(
  rate: Pick<RateCardRateDto, 'validFrom' | 'validTo'>,
): RateCardStatus {
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  const validFrom = new Date(rate.validFrom);
  validFrom.setHours(0, 0, 0, 0);
  const validTo = rate.validTo ? new Date(rate.validTo) : null;
  validTo?.setHours(0, 0, 0, 0);

  if (validFrom > today) {
    return 'future';
  }

  if (validTo && validTo < today) {
    return 'expired';
  }

  return 'current';
}
