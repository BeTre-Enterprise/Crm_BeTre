/* eslint-disable */

import { ServiceCatalogCategory } from '../models/service-catalog-category';
import { ServiceCatalogDefaultUnit } from '../models/service-catalog-default-unit';
export interface ServiceCatalogItemDto {
  category?: ServiceCatalogCategory;
  code?: string;
  createdAt?: string;
  defaultUnit?: ServiceCatalogDefaultUnit;
  description?: string | null;
  id?: string;
  isActive?: boolean;
  name?: string;
  tags?: string | null;
  updatedAt?: string | null;
}
