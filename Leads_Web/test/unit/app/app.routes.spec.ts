import { routes } from '../../../src/app/app.routes';

describe('app routes', () => {
  it('should redirect /app to dashboard', () => {
    const appRoute = routes.find((route) => route.path === 'app');
    const defaultChild = appRoute?.children?.find((route) => route.path === '');

    expect(defaultChild?.redirectTo).toBe('dashboard');
  });

  it('should keep authenticated features under /app', () => {
    const appRoute = routes.find((route) => route.path === 'app');

    expect(appRoute?.canActivate?.length).toBeGreaterThan(0);
    expect(appRoute?.canActivateChild?.length).toBeGreaterThan(0);
    expect(appRoute?.children?.some((route) => route.path === 'opportunities')).toBe(true);
  });

  it('should expose the public lead helper outside the authenticated shell', () => {
    const publicRoute = routes.find((route) => route.path === 'public/lead-test');

    expect(publicRoute).toBeTruthy();
    expect(publicRoute?.canActivate).toBeUndefined();
    expect(publicRoute?.loadComponent).toBeTruthy();
  });

  it('should protect user management with the users capabilities', () => {
    const appRoute = routes.find((route) => route.path === 'app');
    const usersRoute = appRoute?.children?.find((route) => route.path === 'users');

    expect(usersRoute?.canActivate?.length).toBeGreaterThan(0);
    expect(usersRoute?.data?.['capabilities']).toEqual(['users.read']);
    expect(usersRoute?.children?.some((route) => route.path === 'new')).toBe(true);
    expect(usersRoute?.children?.some((route) => route.path === ':id/edit')).toBe(true);
  });

  it('should protect the reference catalogs with pipeline-config.read', () => {



    const appRoute = routes.find((route) => route.path === 'app');
    const catalogsRoute = appRoute?.children?.find((route) => route.path === 'reference-catalogs');

    expect(catalogsRoute?.canActivate?.length).toBeGreaterThan(0);
    expect(catalogsRoute?.data?.['capabilities']).toEqual(['pipeline-config.read']);
    expect(catalogsRoute?.children?.some((route) => route.path === ':catalog')).toBe(true);
  });

  it('keeps the old funnel routes working as redirects', () => {


    const appRoute = routes.find((route) => route.path === 'app');

    const categories = appRoute?.children?.find((route) => route.path === 'opportunity-categories');
    expect(categories?.redirectTo).toBe('reference-catalogs/opportunity-categories');

    const stagesRoute = appRoute?.children?.find((route) => route.path === 'opportunity-stages');
    expect(stagesRoute?.children?.find((route) => route.path === '')?.redirectTo).toBe(
      '/app/reference-catalogs/opportunity-stages',
    );


    expect(stagesRoute?.children?.some((route) => route.path === ':id')).toBe(true);
  });

  it('should expose activity detail route under the authenticated shell', () => {
    const appRoute = routes.find((route) => route.path === 'app');
    const activitiesRoute = appRoute?.children?.find((route) => route.path === 'activities');

    expect(activitiesRoute?.children?.some((route) => route.path === ':id')).toBe(true);
    expect(activitiesRoute?.children?.some((route) => route.path === ':id/edit')).toBe(true);
  });

  it('should gate audit logs behind audit.read, not behind a role', () => {
    const appRoute = routes.find((route) => route.path === 'app');
    const auditRoute = appRoute?.children?.find((route) => route.path === 'audit-logs');

    expect(auditRoute?.canActivate?.length).toBeGreaterThan(0);


    expect(auditRoute?.data?.['capabilities']).toEqual(['audit.read']);
    expect(auditRoute?.children?.some((route) => route.path === '')).toBe(true);
    expect(auditRoute?.children?.some((route) => route.path === ':id')).toBe(true);
  });

  it('should protect lgpd operations with the lgpd capabilities', () => {
    const appRoute = routes.find((route) => route.path === 'app');
    const lgpdRoute = appRoute?.children?.find((route) => route.path === 'lgpd');

    expect(lgpdRoute?.canActivate?.length).toBeGreaterThan(0);
    expect(lgpdRoute?.data?.['capabilities']).toEqual(['lgpd.read']);
    expect(lgpdRoute?.children?.some((route) => route.path === '')).toBe(true);
    expect(lgpdRoute?.children?.some((route) => route.path === 'anonymize')).toBe(true);
    expect(lgpdRoute?.children?.some((route) => route.path === 'retention-policies')).toBe(true);
  });

  it('never guards a route by role', () => {


    const withRoles: string[] = [];

    const walk = (
      level: readonly {
        path?: string;
        data?: Record<string, unknown>;
        children?: readonly unknown[];
      }[],
      prefix: string,
    ) => {
      for (const route of level) {
        const path = `${prefix}/${route.path ?? ''}`;
        if (route.data?.['roles']) withRoles.push(path);
        if (route.children) walk(route.children as never, path);
      }
    };

    walk(routes as never, '');

    expect(withRoles).toEqual([]);
  });
});
