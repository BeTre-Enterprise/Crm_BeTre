/* eslint-disable */

export interface PricingTemplateUpsertRequest {
  currency?: string;
  defaultAdjustmentAmount?: number;
  defaultDiscountAmount?: number;
  defaultMarkupPercent?: number;
  description?: string | null;
  name: string;
}
