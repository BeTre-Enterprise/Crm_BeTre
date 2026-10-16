import { computed, effect, inject, Injectable, signal } from '@angular/core';

import { UserPreferencesService } from '@core/preferences/user-preferences.service';

import {
  DEFAULT_THEME,
  isThemePreference,
  THEME_BOOTSTRAP_KEY,
  THEME_COLOR,
  type ResolvedTheme,
  type ThemePreference,
} from './theme.models';

const LIGHT_QUERY = '(prefers-color-scheme: light)';

/**
 * Aplica o tema escolhido pelo usuário ao documento.
 *
 * A preferência vem de `UserPreferencesService`, que já é namespaced por usuário —
 * então trocar de conta no mesmo navegador troca o tema junto, sem vazar a escolha de
 * uma pessoa para outra.
 *
 * Em `system`, quem decide é o sistema operacional. O CSS já reage sozinho pela media
 * query; o serviço acompanha a mudança para manter `color-scheme` e a cor da barra do
 * navegador coerentes, e para expor a aparência resolvida a quem precisar dela.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly preferencesService = inject(UserPreferencesService);

  private readonly mediaQuery = this.createMediaQuery();
  private readonly systemPrefersLight = signal(this.mediaQuery?.matches ?? false);

  /** O que o usuário escolheu: `dark`, `light` ou `system`. */
  readonly preference = computed<ThemePreference>(() => {
    const stored = this.preferencesService.preferences().theme;
    return isThemePreference(stored) ? stored : DEFAULT_THEME;
  });

  /** A aparência que está de fato na tela. */
  readonly resolved = computed<ResolvedTheme>(() => {
    const preference = this.preference();
    if (preference !== 'system') return preference;
    return this.systemPrefersLight() ? 'light' : 'dark';
  });

  constructor() {
    this.mediaQuery?.addEventListener('change', (event) =>
      this.systemPrefersLight.set(event.matches),
    );

    effect(() => this.apply(this.preference(), this.resolved()));
  }

  set(preference: ThemePreference): void {
    this.preferencesService.update({ theme: preference });
  }

  private apply(preference: ThemePreference, resolved: ResolvedTheme): void {
    const root = document.documentElement;
    root.setAttribute('data-theme', preference);
    root.style.colorScheme = resolved;

    const themeColor = document.querySelector('meta[name="theme-color"]');
    themeColor?.setAttribute('content', THEME_COLOR[resolved]);

    try {
      localStorage.setItem(THEME_BOOTSTRAP_KEY, preference);
    } catch {
      // Preferência continua válida na sessão mesmo sem persistir o cache.
    }
  }

  private createMediaQuery(): MediaQueryList | null {
    return typeof window !== 'undefined' && typeof window.matchMedia === 'function'
      ? window.matchMedia(LIGHT_QUERY)
      : null;
  }
}
