import type { AuthUserDto } from '@core/api/generated';

import { can, canAll, canAny, capabilitiesOf, scopeOf } from '@core/auth/capabilities';

function session(capabilities: Record<string, string>): AuthUserDto {
  return { capabilities } as unknown as AuthUserDto;
}

describe('capabilities', () => {
  it('reads the map the backend sent instead of deriving it from roles', () => {
    const user = session({ 'leads.read': 'all', 'leads.write': 'mine' });

    expect(capabilitiesOf(user)).toEqual({ 'leads.read': 'all', 'leads.write': 'mine' });
    expect(can(user, 'leads.write')).toBe(true);
    expect(can(user, 'leads.delete')).toBe(false);
  });

  it('treats a session without capabilities as able to do nothing', () => {


    expect(can(null, 'leads.read')).toBe(false);
    expect(can(undefined, 'leads.read')).toBe(false);
    expect(can({} as AuthUserDto, 'leads.read')).toBe(false);
  });

  it('does not confuse a narrow scope with the absence of the capability', () => {


    const user = session({ 'opportunities.delete': 'mine' });

    expect(can(user, 'opportunities.delete')).toBe(true);
    expect(scopeOf(user, 'opportunities.delete')).toBe('mine');
    expect(scopeOf(user, 'opportunities.close')).toBeNull();
  });

  it('requires every capability in canAll and any in canAny', () => {
    const user = session({ 'estimates.read': 'all', 'estimates.write': 'all' });

    expect(canAll(user, ['estimates.read', 'estimates.write'])).toBe(true);
    expect(canAll(user, ['estimates.read', 'estimates.approve'])).toBe(false);
    expect(canAny(user, ['estimates.approve', 'estimates.write'])).toBe(true);
    expect(canAny(user, ['estimates.approve', 'estimates.delete'])).toBe(false);
  });

  it('lets an empty requirement through canAll, as a route with no capabilities does', () => {
    expect(canAll(session({}), [])).toBe(true);
  });
});
