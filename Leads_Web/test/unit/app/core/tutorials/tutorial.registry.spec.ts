import { describe, expect, it } from 'vitest';

import { MAIN_NAVIGATION } from '@core/navigation/main-navigation';

import { findTutorialForRoute, TUTORIALS } from '@core/tutorials/tutorial.registry';

describe('tutorial registry', () => {
  it('registers every required product area', () => {
    const ids = new Set(TUTORIALS.map((tutorial) => tutorial.id));

    expect(
      [
        'onboarding',
        'dashboard',
        'my-work',
        'leads',
        'companies',
        'contacts',
        'opportunities',
        'pipeline',
        'activities',
        'estimates',
        'proposals',
        'service-catalog',
        'labor-roles',
        'rate-card',
        'users',
        'reference-catalogs',
        'audit-logs',
        'lgpd',
        'notifications',
        'settings',
        'profile',
      ].every((id) => ids.has(id)),
    ).toBe(true);
  });

  it('keeps the reference-catalog tour reachable from the old routes', () => {


    expect(findTutorialForRoute('/app/reference-catalogs/commercial-sources')?.id).toBe(
      'reference-catalogs',
    );
    expect(findTutorialForRoute('/app/opportunity-stages')?.id).toBe('reference-catalogs');
    expect(findTutorialForRoute('/app/opportunity-categories')?.id).toBe('reference-catalogs');
  });

  it('prefers the pipeline tour over the generic opportunities tour', () => {
    expect(findTutorialForRoute('/app/opportunities/board')?.id).toBe('pipeline');
    expect(findTutorialForRoute('/app/opportunities/abc-123')?.id).toBe('opportunities');
  });

  it('maps nested LGPD routes to the same contextual tour', () => {
    expect(findTutorialForRoute('/app/lgpd/anonymize')?.id).toBe('lgpd');
    expect(findTutorialForRoute('/app/lgpd/retention-policies')?.id).toBe('lgpd');
  });

  it('groups the help centre by the same names the menu uses', () => {



    const menu = new Set(MAIN_NAVIGATION.map((group) => group.label));
    const extras = new Set(['Geral', 'Conta']);

    const orphans = TUTORIALS.map((tutorial) => tutorial.category).filter(
      (category) => !menu.has(category) && !extras.has(category),
    );

    expect([...new Set(orphans)]).toEqual([]);
  });

  it('tells the onboarding reader the menu it will actually see', () => {


    const navigation = TUTORIALS.find((tutorial) => tutorial.id === 'onboarding')?.steps.find(
      (step) => step.id === 'navigation',
    );

    for (const group of MAIN_NAVIGATION) {
      expect(navigation?.description).toContain(group.label);
    }
  });

  it('explains the search the product has, not the one it had', () => {


    const search = TUTORIALS.find((tutorial) => tutorial.id === 'onboarding')?.steps.find(
      (step) => step.id === 'search',
    );

    expect(search?.description).toContain('Ctrl K');
  });

  it('never leaves a step pointing at nothing', () => {



    const malformed = TUTORIALS.flatMap((tutorial) =>
      tutorial.steps
        .filter((step) => step.selector !== undefined)
        .filter((step) => !step.selector?.includes('data-tour='))
        .map((step) => `${tutorial.id}/${step.id}`),
    );

    expect(malformed).toEqual([]);
  });
});
