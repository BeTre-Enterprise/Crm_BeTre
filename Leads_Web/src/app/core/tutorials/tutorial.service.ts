import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { hasAnyRole } from '@core/auth/auth.permissions';

import type { TutorialDefinition } from './tutorial.models';
import {
  findTutorialById,
  findTutorialForRoute,
  TUTORIALS,
  TUTORIAL_VERSION,
} from './tutorial.registry';
import { TutorialPersistenceService } from './tutorial-persistence.service';

@Injectable({ providedIn: 'root' })
export class TutorialService {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly persistence = inject(TutorialPersistenceService);

  private readonly activeTourState = signal<TutorialDefinition | null>(null);
  private readonly stepIndexState = signal(0);
  private readonly libraryOpenState = signal(false);
  private readonly currentUrlState = signal(this.router.url);
  private autoCheckedUserKey: string | null = null;
  private startSequence = 0;

  readonly activeTour = this.activeTourState.asReadonly();
  readonly stepIndex = this.stepIndexState.asReadonly();
  readonly libraryOpen = this.libraryOpenState.asReadonly();
  readonly currentStep = computed(
    () => this.activeTourState()?.steps[this.stepIndexState()] ?? null,
  );
  readonly totalSteps = computed(() => this.activeTourState()?.steps.length ?? 0);
  readonly isFirstStep = computed(() => this.stepIndexState() === 0);
  readonly isLastStep = computed(
    () => this.stepIndexState() === Math.max(0, this.totalSteps() - 1),
  );
  readonly currentPageTour = computed(() => {
    const tutorial = findTutorialForRoute(this.currentUrlState());
    return tutorial && this.canAccess(tutorial) ? tutorial : null;
  });
  readonly availableTutorials = computed(() =>
    TUTORIALS.filter((tutorial) => this.canAccess(tutorial)),
  );

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((event) => {
        this.currentUrlState.set(event.urlAfterRedirects);
        this.libraryOpenState.set(false);
      });
  }

  considerAutoStart(): void {
    const user = this.auth.user();
    if (!user || !this.isAuthenticated()) return;

    const userKey = this.persistence.userKey();
    const autoCheckKey = `${userKey}:${TUTORIAL_VERSION}`;
    if (this.autoCheckedUserKey === autoCheckKey) return;

    const progress = this.persistence.read();
    if (progress.lastSeenTutorialVersion === TUTORIAL_VERSION) return;

    this.autoCheckedUserKey = autoCheckKey;
    window.setTimeout(() => {
      const latestProgress = this.persistence.read();
      if (
        this.isAuthenticated() &&
        this.persistence.userKey() === userKey &&
        latestProgress.lastSeenTutorialVersion !== TUTORIAL_VERSION &&
        !this.activeTourState()
      ) {
        void this.start('onboarding', true);
      }
    }, 450);
  }

  openLibrary(): void {
    this.libraryOpenState.set(true);
  }

  closeLibrary(): void {
    this.libraryOpenState.set(false);
  }

  startCurrentPage(): void {
    const tutorial = this.currentPageTour();
    if (tutorial) {
      void this.start(tutorial.id);
    }
  }

  async start(id: string, automatic = false, restart = false): Promise<void> {
    const tutorial = findTutorialById(id);
    if (!tutorial || !this.canAccess(tutorial)) return;

    const sequence = ++this.startSequence;
    this.libraryOpenState.set(false);

    if (tutorial.route && !this.currentUrlState().startsWith(tutorial.route)) {
      const navigated = await this.router.navigateByUrl(tutorial.route);
      if (!navigated || sequence !== this.startSequence) return;
    }

    window.setTimeout(() => {
      if (sequence !== this.startSequence) return;
      const progress = this.persistence.read().progress?.[tutorial.id] ?? 0;
      const resumeAt = automatic || restart ? 0 : Math.min(progress, tutorial.steps.length - 1);
      this.stepIndexState.set(resumeAt);
      this.activeTourState.set(tutorial);
    }, 120);
  }

  next(): void {
    const tour = this.activeTourState();
    if (!tour) return;

    if (this.isLastStep()) {
      this.complete();
      return;
    }

    this.stepIndexState.update((index) => index + 1);
    this.persistStep();
  }

  previous(): void {
    if (this.isFirstStep()) return;
    this.stepIndexState.update((index) => index - 1);
    this.persistStep();
  }

  dismiss(): void {
    const tour = this.activeTourState();
    if (!tour) return;

    this.persistence.update((current) => ({
      ...current,
      lastSeenTutorialVersion:
        tour.id === 'onboarding' ? TUTORIAL_VERSION : current.lastSeenTutorialVersion,
      progress: {
        ...current.progress,
        [tour.id]: 0,
      },
    }));
    this.activeTourState.set(null);
    this.stepIndexState.set(0);
  }

  complete(): void {
    const tour = this.activeTourState();
    if (!tour) return;

    this.persistence.update((current) => ({
      ...current,
      completedOnboardingVersion:
        tour.id === 'onboarding' ? TUTORIAL_VERSION : current.completedOnboardingVersion,
      lastSeenTutorialVersion:
        tour.id === 'onboarding' ? TUTORIAL_VERSION : current.lastSeenTutorialVersion,
      completedTours: {
        ...current.completedTours,
        [tour.id]: TUTORIAL_VERSION,
      },
      progress: {
        ...current.progress,
        [tour.id]: 0,
      },
    }));
    this.activeTourState.set(null);
    this.stepIndexState.set(0);
  }

  isCompleted(tutorialId: string): boolean {
    return this.persistence.read().completedTours?.[tutorialId] === TUTORIAL_VERSION;
  }

  private persistStep(): void {
    const tour = this.activeTourState();
    if (!tour) return;

    this.persistence.update((current) => ({
      ...current,
      progress: {
        ...current.progress,
        [tour.id]: this.stepIndexState(),
      },
    }));
  }

  private canAccess(tutorial: TutorialDefinition): boolean {
    return !tutorial.roles?.length || hasAnyRole(this.auth.user(), tutorial.roles);
  }

  private isAuthenticated(): boolean {
    const status = (this.auth as { status?: () => string }).status;
    return typeof status === 'function' ? status() === 'authenticated' : this.auth.user() !== null;
  }
}
