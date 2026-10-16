export type EstimateStatus = 'Draft' | 'Approved';

export interface PagedResult<T> {
  items?: readonly T[];
  total?: number;
  page?: number;
  pageSize?: number;
}

export interface EstimateFilters {
  page?: number;
  pageSize?: number;
  opportunityId?: string | null;
  status?: EstimateStatus | '' | null;
  sortBy?: string | null;
  sortDir?: 'asc' | 'desc' | null;
}

export interface EstimateLineDto {
  id?: string;
  laborRoleId?: string;
  laborRoleName?: string | null;
  description?: string | null;
  hours?: number;
  hourlyRateSnapshot?: number;
  lineTotal?: number;
}

export interface EstimateTextItemDto {
  id?: string;
  text?: string;
}

export interface EstimateDto {
  id?: string;
  opportunityId?: string;
  ownerUserId?: string | null;
  ownerName?: string | null;
  version?: number;
  status?: EstimateStatus;
  validUntil?: string | null;
  notes?: string | null;
  totalHours?: number;
  totalCost?: number;
  currency?: string;
  markupPercent?: number;
  grossPrice?: number;
  discountAmount?: number;
  adjustmentAmount?: number;
  finalPrice?: number;
  totalPrice?: number;
  createdAt?: string;
  updatedAt?: string | null;
  rowVersion?: string | number[] | null;
}

export interface EstimateDetailsDto extends EstimateDto {
  lines?: readonly EstimateLineDto[];
  assumptions?: readonly EstimateTextItemDto[];
  outOfScope?: readonly EstimateTextItemDto[];
}

export interface EstimateLineRequest {
  laborRoleId: string;
  description?: string | null;
  hours: number;
}

export interface EstimateUpsertRequest {
  validUntil?: string | null;
  notes?: string | null;
  lines?: readonly EstimateLineRequest[] | null;
  assumptions?: readonly string[] | null;
  outOfScope?: readonly string[] | null;
  currency?: string | null;
  markupPercent?: number | null;
  discountAmount?: number | null;
  adjustmentAmount?: number | null;
  rowVersion?: string | number[] | null;
}

export interface LaborRoleDto {
  id?: string;
  name?: string;
  level?: string | null;
  description?: string | null;
  isActive?: boolean;
}
