import { HttpClient, HttpContext } from '@angular/common/http';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ConcurrencyConflictService } from '@core/errors/concurrency-conflict.service';
import { SUPPRESS_ERROR_TOAST } from '@core/http/error-toast-context';
import { ToastService } from '@core/services/toast.service';

import { errorInterceptor } from '@core/interceptors/error.interceptor';

describe('errorInterceptor', () => {
  function setup() {
    const auth = {
      clearSession: vi.fn(),
      getTokenSnapshot: vi.fn(),
      refreshSession: vi.fn().mockReturnValue(throwError(() => new Error('refresh failed'))),
    };
    const router = {
      navigate: vi.fn().mockResolvedValue(true),
    };
    const toasts = {
      warning: vi.fn(),
      error: vi.fn(),
      info: vi.fn(),
      httpError: vi.fn(),
    };
    const concurrency = {
      report: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
        { provide: ToastService, useValue: toasts },
        { provide: ConcurrencyConflictService, useValue: concurrency },
      ],
    });

    return {
      auth,
      router,
      toasts,
      concurrency,
      http: TestBed.inject(HttpClient),
      controller: TestBed.inject(HttpTestingController),
    };
  }

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('should clear session and redirect to login on protected 401', () => {
    const { http, controller, auth, router, toasts } = setup();

    http.get('/api/v1/users').subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/users').flush(apiError(401, 'Unauthorized'), {
      status: 401,
      statusText: 'Unauthorized',
    });

    expect(auth.clearSession).toHaveBeenCalledOnce();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { reason: 'expired' },
    });
    expect(toasts.warning).toHaveBeenCalledWith('Sessão expirada', 'Unauthorized');
  });

  it('should greet an anonymous first visit in silence, not with an error', () => {




    const { http, controller, toasts, router, auth } = setup();

    http.post('/api/v1/auth/refresh', {}).subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/auth/refresh').flush(apiError(401, 'Invalid refresh token'), {
      status: 401,
      statusText: 'Unauthorized',
    });

    expect(toasts.httpError).not.toHaveBeenCalled();
    expect(toasts.warning).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
    expect(auth.refreshSession).not.toHaveBeenCalled();
  });

  it('should leave a wrong password to the login form, without a toast', () => {


    const { http, controller, toasts } = setup();

    http.post('/api/v1/auth/login', {}).subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/auth/login').flush(apiError(401, 'Credenciais inválidas'), {
      status: 401,
      statusText: 'Unauthorized',
    });

    expect(toasts.httpError).not.toHaveBeenCalled();
    expect(toasts.warning).not.toHaveBeenCalled();
  });

  it('should redirect to forbidden on 403', () => {
    const { http, controller, router, toasts } = setup();

    http.get('/api/v1/admin').subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/admin').flush(apiError(403, 'Forbidden'), {
      status: 403,
      statusText: 'Forbidden',
    });

    expect(router.navigate).toHaveBeenCalledWith(['/forbidden']);
    expect(toasts.error).toHaveBeenCalledWith('Acesso negado', 'Forbidden');
  });

  it('should show conflict feedback on a 409 that is not a concurrency conflict', () => {
    const { http, controller, toasts, concurrency } = setup();

    http.post('/api/v1/leads/1/convert', {}).subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/leads/1/convert').flush(apiError(409, 'Lead ja convertido'), {
      status: 409,
      statusText: 'Conflict',
    });

    expect(toasts.httpError).toHaveBeenCalledWith(
      'warning',
      'Conflito de atualização',
      'Lead ja convertido',
    );
    expect(concurrency.report).not.toHaveBeenCalled();
  });

  it('should turn a concurrency conflict into an explicit reconciliation choice', () => {
    const { http, controller, toasts, concurrency } = setup();

    http.put('/api/v1/companies/1', {}).subscribe({ error: () => undefined });
    controller
      .expectOne('/api/v1/companies/1')
      .flush(
        { ...apiError(409, 'Registro alterado por outro processo.'), code: 'concurrency_conflict' },
        { status: 409, statusText: 'Conflict' },
      );


    expect(concurrency.report).toHaveBeenCalledOnce();
    expect(concurrency.report.mock.calls[0][0]).toMatchObject({
      status: 409,
      code: 'concurrency_conflict',
    });
    expect(toasts.httpError).not.toHaveBeenCalled();
  });

  it('should keep 422 with field errors out of toasts', () => {
    const { http, controller, toasts } = setup();

    http.post('/api/v1/proposals/1/send', {}).subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/proposals/1/send').flush(
      {
        ...apiError(422, 'Proposta sem itens.'),
        errors: [{ field: 'items', error: 'Informe ao menos um item.' }],
      },
      { status: 422, statusText: 'Unprocessable Content' },
    );

    expect(toasts.httpError).not.toHaveBeenCalled();
  });

  it('should show not found feedback on 404', () => {
    const { http, controller, toasts } = setup();

    http.get('/api/v1/missing').subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/missing').flush(apiError(404, 'Not found'), {
      status: 404,
      statusText: 'Not Found',
    });

    expect(toasts.httpError).toHaveBeenCalledWith('info', 'Não encontrado', 'Not found');
  });

  it('should suppress global feedback for an explicitly silent request', () => {
    const { http, controller, toasts } = setup();

    http
      .get('/api/v1/optional-context', {
        context: new HttpContext().set(SUPPRESS_ERROR_TOAST, true),
      })
      .subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/optional-context').flush(apiError(404, 'Not found'), {
      status: 404,
      statusText: 'Not Found',
    });

    expect(toasts.httpError).not.toHaveBeenCalled();
  });

  it('should leave validation errors for forms to map', () => {
    const { http, controller, toasts } = setup();

    http.post('/api/v1/users', {}).subscribe({ error: () => undefined });
    controller.expectOne('/api/v1/users').flush(
      {
        ...apiError(400, 'Validation failed'),
        errors: [{ field: 'Email', error: 'Required.' }],
      },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(toasts.httpError).not.toHaveBeenCalled();
  });
});

function apiError(status: number, message: string) {
  return {
    status,
    message,
    code: 'test_error',
    requestId: 'request-id',
    traceId: 'trace-id',
    errors: null,
  };
}
