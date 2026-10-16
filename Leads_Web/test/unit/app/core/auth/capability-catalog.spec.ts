import type { Capability } from '@core/api/generated';

import { CAPABILITY_LABELS, groupGrantedCapabilities, scopeLabel } from '@core/auth/capability-catalog';

const CONTRACT_CAPABILITIES: readonly Capability[] = [
  'leads.read',
  'leads.read-sensitive',
  'leads.write',
  'leads.assign',
  'leads.qualify',
  'leads.merge',
  'leads.delete',
  'companies.read',
  'companies.write',
  'companies.merge',
  'companies.archive',
  'contacts.read',
  'contacts.write',
  'contacts.merge',
  'contacts.delete',
  'opportunities.read',
  'opportunities.write',
  'opportunities.move-stage',
  'opportunities.close',
  'opportunities.delete',
  'activities.read',
  'activities.write',
  'activities.complete',
  'activities.delete',
  'estimates.read',
  'estimates.write',
  'estimates.approve',
  'estimates.delete',
  'proposals.read',
  'proposals.write',
  'proposals.send',
  'proposals.decide',
  'proposals.export',
  'proposals.delete',
  'attachments.read',
  'attachments.write',
  'attachments.download',
  'notes.read',
  'notes.write',
  'timeline.read',
  'timeline.write',
  'notifications.read-own',
  'notifications.manage-own',
  'catalog.read',
  'catalog.write',
  'catalog.delete',
  'pipeline-config.read',
  'pipeline-config.write',
  'pipeline-config.delete',
  'communication-templates.read',
  'communication-templates.write',
  'communication-automations.read',
  'communication-automations.write',
  'crm.read',
  'search.read',
  'audit.read',
  'lgpd.read',
  'lgpd.export',
  'lgpd.anonymize',
  'users.read',
  'users.write',
  'users.reset-password',
  'users.delete',
];

describe('capability catalog', () => {
  it('labels every capability the contract publishes', () => {


    const missing = CONTRACT_CAPABILITIES.filter((capability) => !CAPABILITY_LABELS[capability]);

    expect(missing).toEqual([]);
  });

  it('never labels a capability the contract no longer has', () => {


    const known = new Set<string>(CONTRACT_CAPABILITIES);
    const orphans = Object.keys(CAPABILITY_LABELS).filter((name) => !known.has(name));

    expect(orphans).toEqual([]);
  });

  it('groups only what was granted, in reading order', () => {
    const groups = groupGrantedCapabilities({
      'users.read': 'all',
      'leads.write': 'all',
      'crm.read': 'all',
    });

    expect(groups.map((group) => group.label)).toEqual(['Acesso geral', 'Leads', 'Usuários']);
    expect(groups[1].capabilities).toEqual(['leads.write']);
  });

  it('merges resources that share a group heading', () => {
    const groups = groupGrantedCapabilities({ 'notes.write': 'all', 'timeline.read': 'all' });

    expect(groups).toHaveLength(1);
    expect(groups[0].label).toBe('Notas e timeline');
    expect(groups[0].capabilities).toEqual(['notes.write', 'timeline.read']);
  });

  it('returns nothing for a session that was granted nothing', () => {
    expect(groupGrantedCapabilities({})).toEqual([]);
  });

  it('only annotates a scope that narrows the action', () => {
    expect(scopeLabel('all')).toBeNull();
    expect(scopeLabel('mine')).toBe('somente os próprios registros');
    expect(scopeLabel('team')).toBe('somente registros do time');
  });
});
