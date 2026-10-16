import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import type { AuthUserDto } from '@core/api/generated';

import { AuthService } from '@core/auth/auth.service';
import { AUTH_TOKEN_STORAGE_KEY } from '@core/auth/token-storage.service';
import { environment } from '@env/environment';

describe('AuthService', () => {
  const api = environment.apiBaseUrl;

  const user: AuthUserDto = {
    id: 'user-1',
    name: 'Admin BeTre',
    email: 'admin@betre.com.br',
    isActive: true,
    roles: ['Admin'],
  };

  function setup() {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });

    return {
      service: TestBed.inject(AuthService),
      controller: TestBed.inject(HttpTestingController),
    };
  }

  beforeEach(() => {
    localStorage.clear();
    TestBed.resetTestingModule();
  });

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    localStorage.clear();
  });

  it('should login successfully and keep the access token only in memory', async () => {
    const { service, controller } = setup();

    const result$ = firstValueFrom(
      service.login({ email: 'admin@betre.com.br', password: 'secret' }),
    );
    const request = controller.expectOne(`${api}/api/v1/auth/login`);
    expect(request.request.withCredentials).toBe(true);
    request.flush({ accessToken: 'jwt-token', user });
    const result = await result$;

    expect(result).toEqual(user);
    expect(service.isAuthenticated()).toBe(true);
    expect(service.user()).toEqual(user);
    expect(service.getTokenSnapshot()).toBe('jwt-token');
    expect(localStorage.getItem(AUTH_TOKEN_STORAGE_KEY)).toBeNull();
  });

  it('should clear session state when login fails', async () => {
    const { service, controller } = setup();

    const result$ = firstValueFrom(
      service.login({ email: 'admin@betre.com.br', password: 'wrong' }),
    );
    controller.expectOne(`${api}/api/v1/auth/login`).flush(null, {
      status: 401,
      statusText: 'Unauthorized',
    });
    await expect(result$).rejects.toBeTruthy();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.user()).toBeNull();
    expect(service.getTokenSnapshot()).toBeNull();
  });

  it('should restore the session through the HttpOnly refresh cookie', async () => {
    localStorage.setItem(AUTH_TOKEN_STORAGE_KEY, 'legacy-token');
    const { service, controller } = setup();

    const result$ = firstValueFrom(service.restoreSession());
    const request = controller.expectOne(`${api}/api/v1/auth/refresh`);
    expect(request.request.withCredentials).toBe(true);
    request.flush({ accessToken: 'refreshed-token', user });
    const result = await result$;

    expect(result).toEqual(user);
    expect(service.isAuthenticated()).toBe(true);
    expect(service.user()).toEqual(user);
    expect(service.getTokenSnapshot()).toBe('refreshed-token');
    expect(localStorage.getItem(AUTH_TOKEN_STORAGE_KEY)).toBeNull();
  });

  it('should remain anonymous when the refresh cookie is invalid', async () => {
    const { service, controller } = setup();

    const result$ = firstValueFrom(service.restoreSession());
    controller.expectOne(`${api}/api/v1/auth/refresh`).flush(null, {
      status: 401,
      statusText: 'Unauthorized',
    });
    const result = await result$;

    expect(result).toBeNull();
    expect(service.isAuthenticated()).toBe(false);
    expect(service.user()).toBeNull();
    expect(service.getTokenSnapshot()).toBeNull();
    expect(localStorage.getItem(AUTH_TOKEN_STORAGE_KEY)).toBeNull();
  });

  it('should logout locally', async () => {
    const { service, controller } = setup();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    const login$ = firstValueFrom(
      service.login({ email: 'admin@betre.com.br', password: 'secret' }),
    );
    controller.expectOne(`${api}/api/v1/auth/login`).flush({ accessToken: 'jwt-token', user });
    await login$;

    service.logout();
    const logoutRequest = controller.expectOne(`${api}/api/v1/auth/logout`);
    expect(logoutRequest.request.withCredentials).toBe(true);
    logoutRequest.flush(null);

    expect(service.isAuthenticated()).toBe(false);
    expect(service.user()).toBeNull();
    expect(service.getTokenSnapshot()).toBeNull();
    expect(navigate).toHaveBeenCalledWith('/login', { replaceUrl: true });
  });
});
