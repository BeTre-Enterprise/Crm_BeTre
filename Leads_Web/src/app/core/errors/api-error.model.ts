export interface FieldError {
  field: string;
  message: string;
}

export interface NormalizedApiError {
  status: number;
  code: string | null;
  message: string;
  fieldErrors: FieldError[];
  requestId: string | null;
  traceId: string | null;
  raw: unknown;
}

/** Código estável devolvido pela API quando o `rowVersion` enviado está obsoleto. */
export const CONCURRENCY_CONFLICT_CODE = 'concurrency_conflict';

export function isConcurrencyConflict(error: NormalizedApiError): boolean {
  return error.status === 409 && error.code === CONCURRENCY_CONFLICT_CODE;
}

export function isForbidden(error: NormalizedApiError): boolean {
  return error.status === 403;
}

export function isNotFound(error: NormalizedApiError): boolean {
  return error.status === 404;
}
