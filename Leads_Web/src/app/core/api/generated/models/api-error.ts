/* eslint-disable */

import { ApiValidationError } from '../models/api-validation-error';
export interface ApiError {
  code?: string | null;
  errors?: Array<ApiValidationError> | null;
  message?: string;
  propertyName?: string | null;
  requestId?: string | null;
  status?: number;
  traceId?: string | null;
}
