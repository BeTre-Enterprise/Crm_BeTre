/* eslint-disable */

import { ServiceCatalogCategory } from '../models/service-catalog-category';
import { ServiceCatalogDefaultUnit } from '../models/service-catalog-default-unit';
export interface ServiceCatalogUpsertRequest {
  category: ServiceCatalogCategory;
  code: string;
  defaultUnit: ServiceCatalogDefaultUnit;
  description?: string | null;
  name: string;
  tags?: string | null;
}
