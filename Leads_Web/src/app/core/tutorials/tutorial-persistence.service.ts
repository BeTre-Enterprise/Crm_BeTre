import { inject, Injectable } from '@angular/core';

import { AuthService } from '@core/auth/auth.service';

import type { TutorialProgress } from './tutorial.models';

const STORAGE_PREFIX = 'betre:tutorials:';

@Injectable({ providedIn: 'root' })
export class TutorialPersistenceService {
  private readonly auth = inject(AuthService);

  read(): TutorialProgress {
    const storage = this.storage();
    if (!storage) return {};

    try {
      return JSON.parse(storage.getItem(this.storageKey()) || '{}') as TutorialProgress;
    } catch {
      return {};
    }
  }

  update(update: (current: TutorialProgress) => TutorialProgress): TutorialProgress {
    const next = update(this.read());
    this.storage()?.setItem(this.storageKey(), JSON.stringify(next));
    return next;
  }

  userKey(): string {
    const user = this.auth.user();
    return user?.id || user?.email || 'anonymous';
  }

  private storageKey(): string {
    return `${STORAGE_PREFIX}${this.userKey()}`;
  }

  private storage(): Storage | null {
    return typeof localStorage === 'undefined' ? null : localStorage;
  }
}
