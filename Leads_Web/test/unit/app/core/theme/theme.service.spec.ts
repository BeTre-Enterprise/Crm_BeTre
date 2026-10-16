import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { AuthService } from '@core/auth/auth.service';
import { UserPreferencesService } from '@core/preferences/user-preferences.service';

import { THEME_BOOTSTRAP_KEY } from '@core/theme/theme.models';
import { ThemeService } from '@core/theme/theme.service';

interface FakeUser {
  id: string;
  email: string;
}

function stubMatchMedia(prefersLight: boolean) {
  const listeners: ((event: MediaQueryListEvent) => void)[] = [];
  const query = {
    matches: prefersLight,
    media: '(prefers-color-scheme: light)',
    addEventListener: (_: string, listener: (event: MediaQueryListEvent) => void) =>
      listeners.push(listener),
    removeEventListener: () => undefined,
  };

  vi.stubGlobal('matchMedia', () => query);

  return {
    query,
    emit(matches: boolean) {
      query.matches = matches;
      listeners.forEach((listener) => listener({ matches } as MediaQueryListEvent));
    },
  };
}

function setup(options: { user?: FakeUser | null; prefersLight?: boolean } = {}) {
  const user = signal<FakeUser | null>(options.user ?? { id: 'user-a', email: 'a@betre.com.br' });
  const media = stubMatchMedia(options.prefersLight ?? false);

  TestBed.configureTestingModule({
    providers: [{ provide: AuthService, useValue: { user } }, UserPreferencesService],
  });

  const service = TestBed.inject(ThemeService);
  TestBed.tick();

  return { service, user, media };
}

function preferenceKey(userId: string): string {
  return `betre:user-preferences:${userId}`;
}

describe('ThemeService', () => {
  beforeEach(() => {
    localStorage.clear();
    document.documentElement.removeAttribute('data-theme');
    document.documentElement.style.colorScheme = '';
    document
      .querySelectorAll('meta[name="theme-color"]')
      .forEach((element) => element.remove());

    const meta = document.createElement('meta');
    meta.setAttribute('name', 'theme-color');
    meta.setAttribute('content', '#0d0d0d');
    document.head.appendChild(meta);
  });

  afterEach(() => {


    vi.unstubAllGlobals();
    if (typeof localStorage === 'undefined' || typeof localStorage.clear !== 'function') {
      const store = new Map<string, string>();
      Object.defineProperty(globalThis, 'localStorage', {
        configurable: true,
        writable: true,
        value: {
          get length() {
            return store.size;
          },
          clear: () => store.clear(),
          getItem: (key: string) => (store.has(key) ? store.get(key)! : null),
          key: (index: number) => [...store.keys()][index] ?? null,
          removeItem: (key: string) => {
            store.delete(key);
          },
          setItem: (key: string, value: string) => {
            store.set(key, String(value));
          },
        } satisfies Storage,
      });
    }
    localStorage.clear();
  });

  it('should start in dark when the user never chose a theme', () => {
    const { service } = setup();

    expect(service.preference()).toBe('dark');
    expect(service.resolved()).toBe('dark');
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(document.documentElement.style.colorScheme).toBe('dark');
  });

  it('should apply a stored preference on bootstrap', () => {
    localStorage.setItem(preferenceKey('user-a'), JSON.stringify({ theme: 'light' }));

    const { service } = setup();

    expect(service.preference()).toBe('light');
    expect(service.resolved()).toBe('light');
    expect(document.querySelector('meta[name="theme-color"]')?.getAttribute('content')).toBe(
      '#f2f2f2',
    );
  });

  it('should follow the operating system in system mode and react to its change', () => {
    localStorage.setItem(preferenceKey('user-a'), JSON.stringify({ theme: 'system' }));

    const { service, media } = setup({ prefersLight: true });

    expect(service.resolved()).toBe('light');

    media.emit(false);
    TestBed.tick();

    expect(service.resolved()).toBe('dark');

    expect(document.documentElement.getAttribute('data-theme')).toBe('system');
    expect(document.documentElement.style.colorScheme).toBe('dark');
  });

  it('should persist the chosen theme for the current user', () => {
    const { service } = setup();

    service.set('light');
    TestBed.tick();

    const stored = JSON.parse(localStorage.getItem(preferenceKey('user-a')) ?? '{}');
    expect(stored.theme).toBe('light');
    expect(service.resolved()).toBe('light');
  });

  it('should not leak the theme between users on the same device', () => {
    localStorage.setItem(preferenceKey('user-a'), JSON.stringify({ theme: 'light' }));
    localStorage.setItem(preferenceKey('user-b'), JSON.stringify({ theme: 'dark' }));

    const { service, user } = setup();
    expect(service.preference()).toBe('light');

    user.set({ id: 'user-b', email: 'b@betre.com.br' });
    TestBed.tick();

    expect(service.preference()).toBe('dark');
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
  });

  it('should fall back to the default namespace after logout', () => {
    localStorage.setItem(preferenceKey('user-a'), JSON.stringify({ theme: 'light' }));

    const { service, user } = setup();
    expect(service.preference()).toBe('light');

    user.set(null);
    TestBed.tick();



    expect(service.preference()).toBe('dark');
    expect(localStorage.getItem(THEME_BOOTSTRAP_KEY)).toBe('dark');
  });

  it('should keep the bootstrap cache in sync so the next boot has no flash', () => {
    const { service } = setup();

    service.set('system');
    TestBed.tick();

    expect(localStorage.getItem(THEME_BOOTSTRAP_KEY)).toBe('system');
  });

  it('should ignore an invalid stored theme instead of breaking the app', () => {
    localStorage.setItem(preferenceKey('user-a'), JSON.stringify({ theme: 'neon' }));

    const { service } = setup();

    expect(service.preference()).toBe('dark');
  });
});
