export interface PagedResult<T> {
  items?: readonly T[];
  total?: number;
  page?: number;
  pageSize?: number;
}

export interface PricingTemplateFilters {
  page?: number;
  pageSize?: number;
  isActive?: boolean | null;
  query?: string | null;
}

export interface PricingTemplateDto {
  id?: string;
  name?: string;
  description?: string | null;
  currency?: string;
  defaultMarkupPercent?: number;
  defaultDiscountAmount?: number;
  defaultAdjustmentAmount?: number;
  isActive?: boolean;
  createdAt?: string;
  updatedAt?: string | null;
}

export interface PricingTemplateUpsertRequest {
  name: string;
  description?: string | null;
  currency?: string;
  defaultMarkupPercent?: number | null;
  defaultDiscountAmount?: number | null;
  defaultAdjustmentAmount?: number | null;
}
