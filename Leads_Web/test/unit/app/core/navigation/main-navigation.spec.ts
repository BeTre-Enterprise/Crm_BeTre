import type { AuthUserDto, Capability } from '@core/api/generated';

import { getVisibleNavigationGroups, MAIN_NAVIGATION } from '@core/navigation/main-navigation';

function session(...capabilities: Capability[]): AuthUserDto {
  return {
    capabilities: Object.fromEntries(capabilities.map((capability) => [capability, 'all'])),
  } as unknown as AuthUserDto;
}

function visibleRoutes(user: AuthUserDto): string[] {
  return getVisibleNavigationGroups(user)
    .flatMap((group) => group.items)
    .map((item) => item.route);
}

describe('main navigation', () => {
  it('shows each item to whoever has the capability behind it', () => {
    const routes = visibleRoutes(
      session('crm.read', 'leads.read', 'users.read', 'pipeline-config.read'),
    );

    expect(routes).toContain('/app/dashboard');
    expect(routes).toContain('/app/leads');
    expect(routes).toContain('/app/users');
    expect(routes).toContain('/app/reference-catalogs');
    expect(routes).not.toContain('/app/companies');
  });

  it('hides audit logs from a session that only reads the CRM', () => {



    const reader = session(
      'crm.read',
      'leads.read',
      'companies.read',
      'contacts.read',
      'opportunities.read',
      'activities.read',
      'estimates.read',
      'proposals.read',
      'catalog.read',
    );

    const routes = visibleRoutes(reader);

    expect(routes).toContain('/app/leads');
    expect(routes).toContain('/app/rate-card');
    expect(routes).not.toContain('/app/audit-logs');
    expect(routes).not.toContain('/app/users');
    expect(routes).not.toContain('/app/lgpd');
  });

  it('shows audit logs to whoever can read the audit, whatever their role', () => {
    expect(visibleRoutes(session('audit.read'))).toEqual(['/app/audit-logs']);
  });

  it('drops a group once nothing inside it is visible', () => {
    const groups = getVisibleNavigationGroups(session('crm.read'));

    expect(groups.map((group) => group.id)).not.toContain('administration');
    expect(groups.map((group) => group.id)).toContain('operation');
  });

  it('puts the day before the funnel, and configuration after both', () => {



    expect(MAIN_NAVIGATION.map((group) => group.id)).toEqual([
      'operation',
      'commercial',
      'configuration',
      'administration',
    ]);
  });

  it('keeps the price base out of the commercial group', () => {
    const commercial = MAIN_NAVIGATION.find((group) => group.id === 'commercial');
    const configuration = MAIN_NAVIGATION.find((group) => group.id === 'configuration');

    expect(commercial?.items.map((item) => item.route)).not.toContain('/app/rate-card');
    expect(configuration?.items.map((item) => item.route)).toEqual([
      '/app/service-catalog',
      '/app/labor-roles',
      '/app/rate-card',
      '/app/reference-catalogs',
      '/app/communication',
    ]);
  });

  it('follows the commercial chain in the order it happens', () => {


    const commercial = MAIN_NAVIGATION.find((group) => group.id === 'commercial');

    expect(commercial?.items.map((item) => item.label)).toEqual([
      'Leads',
      'Empresas',
      'Contatos',
      'Oportunidades',
      'Pipeline',
      'Estimativas',
      'Propostas',
    ]);
  });

  it('never names a group after an item inside it', () => {


    for (const group of MAIN_NAVIGATION) {
      const labels = group.items.map((item) => item.label.toLocaleLowerCase('pt-BR'));
      expect(labels).not.toContain(group.label.toLocaleLowerCase('pt-BR'));
    }
  });

  it('gives every item its own icon', () => {


    const icons = MAIN_NAVIGATION.flatMap((group) => group.items).map((item) => item.icon);

    expect(new Set(icons).size).toBe(icons.length);
  });

  it('shows nothing to a session with no capabilities', () => {
    expect(getVisibleNavigationGroups(null)).toEqual([]);
    expect(getVisibleNavigationGroups(session())).toEqual([]);
  });

  it('never leaves an item without a capability behind it', () => {

    const orphans = MAIN_NAVIGATION.flatMap((group) => group.items).filter(
      (item) => item.capabilities.length === 0,
    );

    expect(orphans.map((item) => item.route)).toEqual([]);
  });
});
