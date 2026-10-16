import { effect, inject, Injectable, signal } from '@angular/core';

import { AuthService } from '@core/auth/auth.service';
import { DEFAULT_THEME, isThemePreference, type ThemePreference } from '@core/theme/theme.models';

export interface UserPreferences {
  timeZone: string;
  theme: ThemePreference;
}

export const DEFAULT_TIME_ZONE = 'America/Sao_Paulo';

const STORAGE_PREFIX = 'betre:user-preferences:';
const FALLBACK_KEY = `${STORAGE_PREFIX}default`;

/**
 * Preferências de UX por usuário, guardadas em `localStorage` com chave namespaced por
 * `user.id` (ou e-mail).
 *
 * O namespace importa: dois usuários no mesmo navegador precisam de preferências
 * independentes. Trocar de conta troca a chave, e o `effect` abaixo relê o estado.
 *
 * **Limitação conhecida:** a persistência é local ao dispositivo. Não existe hoje um
 * contrato de `UserPreferences` na API, então entrar em outro computador começa com os
 * padrões. Quando o contrato existir, este serviço passa a sincronizar com o backend e
 * o armazenamento local vira cache de bootstrap.
 */
@Injectable({ providedIn: 'root' })
export class UserPreferencesService {
  private readonly auth = inject(AuthService);
  private readonly state = signal<UserPreferences>(this.read(FALLBACK_KEY));

  readonly preferences = this.state.asReadonly();

  constructor() {
    effect(() => {
      this.state.set(this.read(this.storageKey()));
    });
  }

  update(preferences: Partial<UserPreferences>): void {
    const next = { ...this.state(), ...preferences };
    this.state.set(next);

    try {
      localStorage.setItem(this.storageKey(), JSON.stringify(next));
    } catch {
      // Sem localStorage a preferência ainda vale para a sessão atual.
    }
  }

  private storageKey(): string {
    const user = typeof this.auth.user === 'function' ? this.auth.user() : null;
    return `${STORAGE_PREFIX}${user?.id || user?.email || 'default'}`;
  }

  /**
   * Leitura tolerante: registros gravados antes de `theme` existir continuam válidos e
   * simplesmente adotam o padrão. Nenhuma migração destrutiva é necessária.
   */
  private read(key: string): UserPreferences {
    try {
      const parsed = JSON.parse(localStorage.getItem(key) || '{}') as Partial<UserPreferences>;
      return {
        timeZone: parsed.timeZone || DEFAULT_TIME_ZONE,
        theme: isThemePreference(parsed.theme) ? parsed.theme : DEFAULT_THEME,
      };
    } catch {
      return { timeZone: DEFAULT_TIME_ZONE, theme: DEFAULT_THEME };
    }
  }
}
