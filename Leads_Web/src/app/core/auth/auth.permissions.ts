import type { AuthUserDto } from '@core/api/generated';

import type { AuthRole } from './auth.models';

export function hasRole(user: AuthUserDto | null | undefined, role: AuthRole): boolean {
  return user?.roles?.includes(role) ?? false;
}

export function hasAnyRole(
  user: AuthUserDto | null | undefined,
  roles: readonly AuthRole[],
): boolean {
  return roles.some((role) => hasRole(user, role));
}
