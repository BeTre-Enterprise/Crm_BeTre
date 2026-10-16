import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, finalize, map, Observable, of, shareReplay, tap, throwError } from 'rxjs';

import type { AuthUserDto, Capability, LoginRequest, LoginResponse } from '@core/api/generated';
import { ApiConfiguration } from '@core/api/generated/api-configuration';

import type { AuthRole, AuthStatus } from './auth.models';
import { hasRole } from './auth.permissions';
import { can, canAll, canAny, scopeOf, type CapabilityScope } from './capabilities';
import { TokenStorageService } from './token-storage.service';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly apiConfig = inject(ApiConfiguration);
  private readonly tokenStorage = inject(TokenStorageService);
  private readonly router = inject(Router);

  private readonly tokenState = signal<string | null>(null);
  private readonly userState = signal<AuthUserDto | null>(null);
  private readonly statusState = signal<AuthStatus>('anonymous');
  private refreshRequest$: Observable<LoginResponse> | null = null;

  readonly token = this.tokenState.asReadonly();
  readonly user = this.userState.asReadonly();
  readonly status = this.statusState.asReadonly();
  readonly isAuthenticated = computed(
    () => this.statusState() === 'authenticated' && this.userState() !== null,
  );
  readonly isLoading = computed(() => this.statusState() === 'loading');

  login(credentials: LoginRequest): Observable<AuthUserDto> {
    this.statusState.set('loading');

    return this.http
      .post<LoginResponse>(this.authUrl('login'), credentials, { withCredentials: true })
      .pipe(
        tap((response) => this.applyLoginResponse(response)),
        map((response) => this.requireUser(response)),
        catchError((error: unknown) => {
          this.clearSession();
          return throwError(() => error);
        }),
      );
  }

  requestPasswordReset(email: string): Observable<void> {
    return this.http.post<void>(this.authUrl('forgot-password'), { email });
  }

  resetPassword(token: string, password: string): Observable<void> {
    return this.http.post<void>(this.authUrl('reset-password'), { token, password });
  }

  requestAccess(request: {
    name: string;
    email: string;
    company?: string;
    message?: string;
  }): Observable<void> {
    return this.http.post<void>(this.authUrl('request-access'), request);
  }

  restoreSession(): Observable<AuthUserDto | null> {
    return this.refreshSession().pipe(catchError(() => of(null)));
  }

  logout(): void {
    this.clearSession();
    this.http
      .post<void>(this.authUrl('logout'), {}, { withCredentials: true })
      .pipe(
        catchError(() => of(undefined)),
        finalize(() => {
          void this.router.navigateByUrl('/login', { replaceUrl: true });
        }),
      )
      .subscribe();
  }

  refreshSession(): Observable<AuthUserDto> {
    if (!this.refreshRequest$) {
      this.statusState.set('loading');
      this.refreshRequest$ = this.http
        .post<LoginResponse>(this.authUrl('refresh'), {}, { withCredentials: true })
        .pipe(
          tap((response) => this.applyLoginResponse(response)),
          catchError((error: unknown) => {
            this.clearSession();
            return throwError(() => error);
          }),
          finalize(() => {
            this.refreshRequest$ = null;
          }),
          shareReplay({ bufferSize: 1, refCount: false }),
        );
    }

    return this.refreshRequest$.pipe(map((response) => this.requireUser(response)));
  }

  clearSession(): void {
    this.tokenStorage.clearToken();
    this.tokenState.set(null);
    this.userState.set(null);
    this.statusState.set('anonymous');
  }

  getTokenSnapshot(): string | null {
    return this.tokenState();
  }

  hasRole(role: AuthRole): boolean {
    return hasRole(this.userState(), role);
  }

  /**
   * Se a sessão pode executar a ação.
   *
   * **Não é autorização.** É reflexo: serve para não oferecer uma ação que vai falhar. O
   * backend recusa a chamada de qualquer forma, e é ele a fonte de verdade — esconder o
   * botão nunca foi controle de acesso.
   */
  can(capability: Capability): boolean {
    return can(this.userState(), capability);
  }

  canAll(capabilities: readonly Capability[]): boolean {
    return canAll(this.userState(), capabilities);
  }

  canAny(capabilities: readonly Capability[]): boolean {
    return canAny(this.userState(), capabilities);
  }

  /** Escopo da capability, ou `null` quando ela não foi concedida. */
  scopeOf(capability: Capability): CapabilityScope | null {
    return scopeOf(this.userState(), capability);
  }

  private applyLoginResponse(response: LoginResponse): void {
    if (!response.accessToken || !response.user) {
      throw new Error('Login response did not include a token and user profile.');
    }

    this.tokenStorage.setToken(response.accessToken);
    this.tokenState.set(response.accessToken);
    this.userState.set(response.user);
    this.statusState.set('authenticated');
  }

  private requireUser(response: LoginResponse): AuthUserDto {
    if (!response.user) {
      throw new Error('Login response did not include a user profile.');
    }

    return response.user;
  }

  private authUrl(
    action:
      | 'login'
      | 'logout'
      | 'refresh'
      | 'forgot-password'
      | 'reset-password'
      | 'request-access'
      | 'email-change-request',
  ): string {
    return `${this.apiConfig.rootUrl}/api/v1/auth/${action}`;
  }
}
