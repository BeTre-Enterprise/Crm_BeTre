import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { normalizeApiError, isValidationError } from '@core/errors/api-error-normalizer';
import { isConcurrencyConflict } from '@core/errors/api-error.model';
import { ConcurrencyConflictService } from '@core/errors/concurrency-conflict.service';
import { SUPPRESS_ERROR_TOAST } from '@core/http/error-toast-context';
import { ToastService } from '@core/services/toast.service';

/**
 * Ponto único de tradução de falha HTTP para feedback ao usuário.
 *
 * Cada status tem um destino definido e apenas um:
 * - **401** tenta renovar a sessão uma vez; se não der, encerra e manda para o login;
 * - **403** avisa e leva para a tela de acesso negado;
 * - **409 `concurrency_conflict`** vira uma escolha explícita de reconciliação, não um
 *   aviso que passa despercebido enquanto o usuário continua editando;
 * - **400/422 com erros de campo** não geram toast: o formulário mostra os erros no campo;
 * - o restante gera um toast genérico, que a feature pode substituir por algo mais
 *   específico (ver `ToastService.httpError`).
 *
 * As rotas `/api/v1/public/` ficam de fora de tudo isso: elas não têm sessão, e o visitante
 * que abre um link de proposta não pode ser levado para uma tela interna do CRM.
 */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const toasts = inject(ToastService);
  const concurrency = inject(ConcurrencyConflictService);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) {
        toasts.httpError('danger', 'Erro inesperado', 'Não foi possível concluir a operação.');
        return throwError(() => error);
      }

      const normalized = normalizeApiError(error);

      // A superfície pública não tem sessão nem telas internas para onde mandar alguém.
      // Levar um visitante ao `/login` ou ao `/forbidden` do CRM contaria a ele que existe um
      // CRM, e o deixaria numa tela que não é dele. A página pública trata o próprio erro.
      if (isPublicEndpoint(request.url)) {
        return throwError(() => error);
      }

      if (normalized.status === 401 && !isAuthEndpoint(request.url)) {
        return auth.refreshSession().pipe(
          switchMap(() => {
            const token = auth.getTokenSnapshot();
            return next(
              token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request,
            );
          }),
          catchError(() => {
            auth.clearSession();
            toasts.warning('Sessão expirada', normalized.message);
            void router.navigate(['/login'], { queryParams: { reason: 'expired' } });
            return throwError(() => error);
          }),
        );
      }

      // 401 do próprio fluxo de autenticação não é surpresa, e quem chamou já sabe o que
      // fazer com ele. No arranque, `restoreSession` pergunta se existe sessão antes de
      // saber a resposta: para quem abre o CRM pela primeira vez, `/auth/refresh` responder
      // 401 é o comportamento correto, não uma falha. Sem esta saída, o status caía no
      // `default` de `showStatusToast` — que não tem caso para 401 — e o visitante anônimo
      // era recebido com "Erro inesperado: Invalid refresh token", um aviso que sobrevivia
      // até depois do login.
      //
      // Credencial errada em `/auth/login` também não passa por aqui: a tela de entrada
      // mostra a mensagem no formulário, onde a pessoa está olhando.
      if (normalized.status === 401) {
        return throwError(() => error);
      }

      if (normalized.status === 403) {
        toasts.error('Acesso negado', normalized.message);
        void router.navigate(['/forbidden']);
        return throwError(() => error);
      }

      // Outra sessão salvou o mesmo registro. Um toast some sozinho e o usuário seguiria
      // editando em cima de um estado obsoleto — a próxima tentativa sobrescreveria o
      // trabalho alheio. Aqui a decisão é do usuário: recarregar ou continuar editando.
      if (isConcurrencyConflict(normalized)) {
        concurrency.report(normalized);
        return throwError(() => error);
      }

      // Erro de campo pertence ao formulário, não a um toast solto na tela.
      if (isValidationError(normalized)) {
        return throwError(() => error);
      }

      if (!request.context.get(SUPPRESS_ERROR_TOAST)) {
        showStatusToast(normalized.status, normalized.message, toasts);
      }
      return throwError(() => error);
    }),
  );
};

/** Rotas abertas por token público, sem sessão. Ver Leads_API#67. */
function isPublicEndpoint(url: string): boolean {
  return url.includes('/api/v1/public/');
}

function isAuthEndpoint(url: string): boolean {
  return (
    url.includes('/auth/login') || url.includes('/auth/refresh') || url.includes('/auth/logout')
  );
}

function showStatusToast(status: number, message: string, toasts: ToastService): void {
  switch (status) {
    case 0:
      toasts.httpError('danger', 'API indisponível', message);
      break;
    case 400:
      toasts.httpError('warning', 'Dados inválidos', message);
      break;
    case 404:
      toasts.httpError('info', 'Não encontrado', message);
      break;
    case 409:
      toasts.httpError('warning', 'Conflito de atualização', message);
      break;
    case 415:
      toasts.httpError('danger', 'Contrato inválido', message);
      break;
    case 422:
      toasts.httpError('warning', 'Operação não permitida agora', message);
      break;
    case 429:
      toasts.httpError('warning', 'Limite excedido', message);
      break;
    case 500:
      toasts.httpError('danger', 'Erro interno', message);
      break;
    default:
      toasts.httpError('danger', 'Erro inesperado', message);
      break;
  }
}
