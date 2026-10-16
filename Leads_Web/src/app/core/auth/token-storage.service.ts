import { Injectable } from '@angular/core';

export const AUTH_TOKEN_STORAGE_KEY = 'betre.crm.accessToken';

@Injectable({ providedIn: 'root' })
export class TokenStorageService {
  private token: string | null = null;

  constructor() {
    // Remove tokens persisted by older versions. The refresh token remains HttpOnly.
    this.getLegacyStorage()?.removeItem(AUTH_TOKEN_STORAGE_KEY);
  }

  getToken(): string | null {
    return this.token;
  }

  setToken(token: string): void {
    this.token = token;
  }

  clearToken(): void {
    this.token = null;
    this.getLegacyStorage()?.removeItem(AUTH_TOKEN_STORAGE_KEY);
  }

  private getLegacyStorage(): Storage | null {
    return typeof localStorage === 'undefined' ? null : localStorage;
  }
}
