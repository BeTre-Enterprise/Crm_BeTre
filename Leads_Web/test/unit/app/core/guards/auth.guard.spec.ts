import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import type { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree } from '@angular/router';

import type { Capability } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { authStub } from '@testing/auth-stub';

import { authGuard } from '@core/guards/auth.guard';
import { capabilityGuard } from '@core/guards/capability.guard';

describe('route guards', () => {
  function setup(state: { authenticated: boolean; capabilities?: readonly Capability[] }) {
    const auth = authStub({
      authenticated: state.authenticated,
      capabilities: state.capabilities ?? [],
    });

    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    });

    return { auth, router: TestBed.inject(Router) };
  }

  function route(capabilities?: readonly Capability[]): ActivatedRouteSnapshot {
    return { data: capabilities ? { capabilities } : {} } as unknown as ActivatedRouteSnapshot;
  }

  beforeEach(() => {
    TestBed.resetTestingModule();
  });

  it('should allow authenticated users through authGuard', () => {
    setup({ authenticated: true });

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/' } as RouterStateSnapshot),
    );

    expect(result).toBe(true);
  });

  it('should block anonymous users through authGuard', () => {
    const { router } = setup({ authenticated: false });

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/pipeline' } as RouterStateSnapshot),
    ) as UrlTree;

    expect(router.serializeUrl(result)).toBe('/login?returnUrl=%2Fpipeline');
  });

  it('should allow a session that has the capability the route requires', () => {
    setup({ authenticated: true, capabilities: ['users.read'] });

    const result = TestBed.runInInjectionContext(() =>
      capabilityGuard(route(['users.read']), { url: '/app/users' } as RouterStateSnapshot),
    );

    expect(result).toBe(true);
  });

  it('should send a session without the capability to /forbidden', () => {
    const { router } = setup({ authenticated: true, capabilities: ['crm.read'] });

    const result = TestBed.runInInjectionContext(() =>
      capabilityGuard(route(['users.read']), { url: '/app/users' } as RouterStateSnapshot),
    ) as UrlTree;

    expect(router.serializeUrl(result)).toBe('/forbidden');
  });

  it('should require every declared capability, not just one of them', () => {
    const { router } = setup({ authenticated: true, capabilities: ['lgpd.read'] });

    const result = TestBed.runInInjectionContext(() =>
      capabilityGuard(route(['lgpd.read', 'lgpd.anonymize']), {
        url: '/app/lgpd/anonymize',
      } as RouterStateSnapshot),
    ) as UrlTree;

    expect(router.serializeUrl(result)).toBe('/forbidden');
  });

  it('should send an anonymous visitor to login, never to /forbidden', () => {


    const { router } = setup({ authenticated: false });

    const result = TestBed.runInInjectionContext(() =>
      capabilityGuard(route(['users.read']), { url: '/app/users' } as RouterStateSnapshot),
    ) as UrlTree;

    expect(router.serializeUrl(result)).toBe('/login?returnUrl=%2Fapp%2Fusers');
  });

  it('should treat a route without capabilities as authenticated-only', () => {
    setup({ authenticated: true });

    const result = TestBed.runInInjectionContext(() =>
      capabilityGuard(route(), { url: '/app/dashboard' } as RouterStateSnapshot),
    );

    expect(result).toBe(true);
  });
});
