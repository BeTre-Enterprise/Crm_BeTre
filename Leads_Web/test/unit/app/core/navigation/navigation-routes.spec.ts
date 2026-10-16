import type { Route } from '@angular/router';
import type { Capability } from '@core/api/generated';
import { routes } from '../../../../../src/app/app.routes';
import { MAIN_NAVIGATION } from '@core/navigation/main-navigation';
function requiredFor(url: string): readonly Capability[] {
    const segments = url.replace(/^\//, '').split('/');
    const required: Capability[] = [];
    let level: readonly Route[] = routes;
    let index = 0;
    while (index < segments.length) {
        const match = level.find((route) => matches(route.path ?? '', segments.slice(index)));
        if (!match)
            throw new Error(`Rota não encontrada em app.routes.ts: ${url}`);
        required.push(...((match.data?.['capabilities'] as Capability[] | undefined) ?? []));
        index += (match.path ?? '').split('/').filter(Boolean).length || 1;
        level = match.children ?? [];
    }
    return [...new Set(required)];
}
function matches(path: string, remaining: readonly string[]): boolean {
    const parts = path.split('/').filter(Boolean);
    if (parts.length === 0 || parts.length > remaining.length)
        return false;
    return parts.every((part, i) => part.startsWith(':') || part === remaining[i]);
}
describe('navigation and route guards', () => {
    const items = MAIN_NAVIGATION.flatMap((group) => group.items);
    it('covers every menu item with a real route', () => {
        expect(() => items.forEach((item) => requiredFor(item.route))).not.toThrow();
    });
    it.each(items.map((item) => [item.route, item] as const))('asks for the same capabilities as the guard on %s', (_route, item) => {
        expect([...item.capabilities].sort()).toEqual([...requiredFor(item.route)].sort());
    });
});
