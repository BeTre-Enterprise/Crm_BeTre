import type { AuthUserDto, Capability } from '@core/api/generated';

/**
 * Até onde uma capability alcança. Espelha `OwnershipScope` do backend.
 *
 * A interface raramente precisa distinguir `mine` de `all` — quem decide sobre qual
 * registro a ação vale é o backend, com o registro em mãos. O escopo aparece aqui para os
 * poucos casos em que a tela precisa explicar por que uma ação existe mas não vale para
 * aquele item.
 */
export type CapabilityScope = 'mine' | 'team' | 'all';

/**
 * O mapa de capabilities da sessão, como vem de `/auth/me`.
 *
 * Chega pronto do backend de propósito: derivá-lo dos papéis aqui seria reimplementar a
 * matriz de permissões no Frontend, e a cópia que diverge é a que engana — uma interface
 * que promete o que o backend nega, ou esconde o que ele permite.
 */
export type CapabilityMap = Readonly<Partial<Record<Capability, CapabilityScope>>>;

export function capabilitiesOf(user: AuthUserDto | null | undefined): CapabilityMap {
  return (user?.capabilities as CapabilityMap | undefined) ?? {};
}

/**
 * Se a sessão pode executar a ação — em qualquer escopo.
 *
 * **Não é autorização.** É reflexo: serve para não oferecer uma ação que vai falhar. O
 * backend recusa a chamada de qualquer forma, e é ele a fonte de verdade.
 */
export function can(user: AuthUserDto | null | undefined, capability: Capability): boolean {
  return capabilitiesOf(user)[capability] !== undefined;
}

/** Se a sessão pode executar **todas** as ações informadas. */
export function canAll(
  user: AuthUserDto | null | undefined,
  capabilities: readonly Capability[],
): boolean {
  return capabilities.every((capability) => can(user, capability));
}

/** Se a sessão pode executar **alguma** das ações informadas. */
export function canAny(
  user: AuthUserDto | null | undefined,
  capabilities: readonly Capability[],
): boolean {
  return capabilities.some((capability) => can(user, capability));
}

/** Escopo da capability, ou `null` quando ela não foi concedida. */
export function scopeOf(
  user: AuthUserDto | null | undefined,
  capability: Capability,
): CapabilityScope | null {
  return capabilitiesOf(user)[capability] ?? null;
}
