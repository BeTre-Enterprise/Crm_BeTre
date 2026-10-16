/** Preferência escolhida pelo usuário. */
export type ThemePreference = 'dark' | 'light' | 'system';

/** Aparência efetivamente aplicada depois de resolver `system`. */
export type ResolvedTheme = 'dark' | 'light';

export const DEFAULT_THEME: ThemePreference = 'dark';

export const THEME_PREFERENCES: readonly ThemePreference[] = ['system', 'light', 'dark'];

/**
 * Cache de bootstrap lido por `public/theme-bootstrap.js` antes da primeira pintura.
 *
 * **Não é a preferência do usuário** — essa vive namespaced por id em
 * `betre:user-preferences:<id>`. Antes do boot ainda não se sabe qual usuário vai
 * autenticar, então este cache guarda apenas a última escolha aplicada neste
 * dispositivo, para evitar o flash de tema incorreto. É reescrito a cada troca de tema
 * e removido no logout.
 */
export const THEME_BOOTSTRAP_KEY = 'betre:theme';

/** Cor da barra do navegador por aparência. Espelha `--color-surface-muted`. */
export const THEME_COLOR: Record<ResolvedTheme, string> = {
  dark: '#0d0d0d',
  light: '#f2f2f2',
};

export function isThemePreference(value: unknown): value is ThemePreference {
  return value === 'dark' || value === 'light' || value === 'system';
}
