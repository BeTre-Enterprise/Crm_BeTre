import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { beforeEach, describe, expect, it } from 'vitest';

import { AuthService } from '@core/auth/auth.service';

import { TutorialPersistenceService } from '@core/tutorials/tutorial-persistence.service';

describe('TutorialPersistenceService', () => {
  const user = signal({ id: 'user-1', email: 'user@betre.com.br' });

  beforeEach(() => {
    localStorage.clear();
    user.set({ id: 'user-1', email: 'user@betre.com.br' });
    TestBed.configureTestingModule({
      providers: [{ provide: AuthService, useValue: { user } }],
    });
  });

  it('persists progress under the authenticated user key', () => {
    const service = TestBed.inject(TutorialPersistenceService);

    service.update(() => ({ lastSeenTutorialVersion: '2026.06' }));

    expect(localStorage.getItem('betre:tutorials:user-1')).toContain('2026.06');
    expect(service.read().lastSeenTutorialVersion).toBe('2026.06');
  });

  it('keeps tutorial state isolated between users', () => {
    const service = TestBed.inject(TutorialPersistenceService);
    service.update(() => ({ completedTours: { dashboard: '2026.06' } }));

    user.set({ id: 'user-2', email: 'other@betre.com.br' });

    expect(service.read()).toEqual({});
  });
});
