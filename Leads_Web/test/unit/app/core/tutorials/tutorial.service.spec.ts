import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { AuthService } from '@core/auth/auth.service';

import type { TutorialProgress } from '@core/tutorials/tutorial.models';
import { TutorialPersistenceService } from '@core/tutorials/tutorial-persistence.service';
import { TutorialService } from '@core/tutorials/tutorial.service';

describe('TutorialService', () => {
  const user = signal({
    id: 'commercial-user',
    email: 'commercial@betre.com.br',
    roles: ['Comercial'] as const,
  });
  let progress: TutorialProgress;

  beforeEach(() => {
    vi.useFakeTimers();
    progress = {};
    user.set({
      id: 'commercial-user',
      email: 'commercial@betre.com.br',
      roles: ['Comercial'] as const,
    });

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { user } },
        {
          provide: TutorialPersistenceService,
          useValue: {
            userKey: () => user().id,
            read: () => progress,
            update: (update: (current: TutorialProgress) => TutorialProgress) => {
              progress = update(progress);
              return progress;
            },
          },
        },
      ],
    });
  });

  it('filters administrative tutorials by the current user role', () => {
    const service = TestBed.inject(TutorialService);
    const ids = service.availableTutorials().map((tutorial) => tutorial.id);

    expect(ids).toContain('dashboard');
    expect(ids).not.toContain('users');
    expect(ids).not.toContain('lgpd');
  });

  it('starts, advances and completes a tutorial', async () => {
    const service = TestBed.inject(TutorialService);
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    const startPromise = service.start('dashboard', false, true);
    await startPromise;
    vi.advanceTimersByTime(130);

    expect(service.activeTour()?.id).toBe('dashboard');
    expect(service.stepIndex()).toBe(0);

    service.next();
    expect(service.stepIndex()).toBe(1);

    while (!service.isLastStep()) {
      service.next();
    }
    service.next();

    expect(service.activeTour()).toBeNull();
    expect(progress.completedTours?.['dashboard']).toBe('2026.06');
  });

  it('does not auto-open again after the current version was seen', () => {
    progress = { lastSeenTutorialVersion: '2026.06' };
    const service = TestBed.inject(TutorialService);

    service.considerAutoStart();
    vi.runAllTimers();

    expect(service.activeTour()).toBeNull();
  });

  it('restarts from the first step after the tutorial is dismissed', async () => {
    const service = TestBed.inject(TutorialService);
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    await service.start('dashboard', false, true);
    vi.advanceTimersByTime(130);
    service.next();
    expect(service.stepIndex()).toBe(1);

    service.dismiss();
    expect(progress.progress?.['dashboard']).toBe(0);

    await service.start('dashboard');
    vi.advanceTimersByTime(130);
    expect(service.stepIndex()).toBe(0);
  });
});
