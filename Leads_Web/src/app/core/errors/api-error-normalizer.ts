import { HttpErrorResponse } from '@angular/common/http';

import type { ApiError } from '@core/api/generated';

import type { FieldError, NormalizedApiError } from './api-error.model';

export function normalizeApiError(error: unknown): NormalizedApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return {
      status: 0,
      code: null,
      message: 'Ocorreu um erro inesperado.',
      fieldErrors: [],
      requestId: null,
      traceId: null,
      raw: error,
    };
  }

  const body = isApiError(error.error) ? error.error : null;

  return {
    status: error.status,
    code: body?.code ?? null,
    message: resolveMessage(error.status, body?.message ?? problemDetailsMessage(error.error)),
    fieldErrors: toFieldErrors(body),
    requestId: body?.requestId ?? null,
    traceId: body?.traceId ?? null,
    raw: error,
  };
}

export function isValidationError(error: NormalizedApiError): boolean {
  return (
    (error.status === 400 || error.status === 422) && error.fieldErrors.length > 0
  );
}

function isApiError(value: unknown): value is ApiError {
  return typeof value === 'object' && value !== null && ('status' in value || 'message' in value);
}

/**
 * A API responde sempre no shape `ApiError` (ADR-0006 do Leads_API). Um `ProblemDetails`
 * só chega aqui se algo entre o app e a API — proxy, gateway, página de erro do servidor —
 * responder por conta própria. Nesse caso ainda queremos uma mensagem utilizável em vez do
 * texto genérico por status.
 */
function problemDetailsMessage(value: unknown): string | undefined {
  if (typeof value !== 'object' || value === null) return undefined;

  const problem = value as { title?: unknown; detail?: unknown };
  const detail = typeof problem.detail === 'string' ? problem.detail.trim() : '';
  const title = typeof problem.title === 'string' ? problem.title.trim() : '';

  return detail || title || undefined;
}

function toFieldErrors(error: ApiError | null): FieldError[] {
  return (
    error?.errors
      ?.filter((item) => !!item.field && !!item.error)
      .map((item) => ({
        field: item.field ?? '',
        message: item.error ?? '',
      })) ?? []
  );
}

function resolveMessage(status: number, apiMessage?: string): string {
  if (apiMessage?.trim()) {
    return apiMessage;
  }

  switch (status) {
    case 0:
      return 'Não foi possível conectar à API.';
    case 400:
      return 'Revise os dados informados.';
    case 401:
      return 'Sua sessão expirou. Entre novamente.';
    case 403:
      return 'Você não tem permissão para executar esta ação.';
    case 404:
      return 'O recurso solicitado não foi encontrado.';
    case 409:
      return 'Este registro foi alterado por outra sessão. Atualize os dados e tente novamente.';
    case 415:
      return 'Formato de requisição não suportado pela API.';
    case 422:
      return 'Não é possível concluir esta operação com os dados informados.';
    case 429:
      return 'Limite de requisições excedido. Aguarde alguns instantes.';
    case 500:
      return 'Erro interno ao processar a solicitação.';
    default:
      return 'Ocorreu um erro inesperado.';
  }
}
