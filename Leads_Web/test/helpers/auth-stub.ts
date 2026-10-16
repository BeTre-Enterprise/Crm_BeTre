import { computed, signal } from '@angular/core';

import type { AuthUserDto, Capability } from '@core/api/generated';
import type { CapabilityScope } from '@core/auth/capabilities';

export interface AuthStubOptions {
  readonly capabilities?: readonly Capability[];

  readonly scopes?: Readonly<Partial<Record<Capability, CapabilityScope>>>;
  readonly user?: Partial<AuthUserDto>;
  readonly authenticated?: boolean;
}

export function authStub(options: AuthStubOptions = {}) {
  const granted: Record<string, CapabilityScope> = {};

  for (const capability of options.capabilities ?? []) granted[capability] = 'all';
  for (const [capability, scope] of Object.entries(options.scopes ?? {})) {
    granted[capability] = scope as CapabilityScope;
  }

  const user = signal<AuthUserDto | null>({
    ...(options.user as AuthUserDto),
    capabilities: granted,
  } as AuthUserDto);

  const has = (capability: Capability) => granted[capability] !== undefined;

  return {
    user,
    token: signal<string | null>('test-token'),
    status: signal(options.authenticated === false ? 'anonymous' : 'authenticated'),
    isAuthenticated: computed(() => options.authenticated !== false),
    isLoading: computed(() => false),
    can: has,
    canAll: (capabilities: readonly Capability[]) => capabilities.every(has),
    canAny: (capabilities: readonly Capability[]) => capabilities.some(has),
    scopeOf: (capability: Capability) => granted[capability] ?? null,
    hasRole: (role: string) => (user()?.roles ?? []).includes(role as never),
  };
}

export const FULL_ACCESS = [
  'crm.read',
  'search.read',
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
  'audit.read',
  'lgpd.read',
  'lgpd.export',
  'lgpd.anonymize',
  'users.read',
  'users.write',
  'users.reset-password',
  'users.delete',
] as const satisfies readonly Capability[];

export const READ_ONLY_ACCESS = FULL_ACCESS.filter(
  (capability) =>
    capability.endsWith('.read') ||
    capability === 'notifications.read-own' ||
    capability === 'notifications.manage-own' ||
    capability === 'attachments.download',
) as readonly Capability[];
