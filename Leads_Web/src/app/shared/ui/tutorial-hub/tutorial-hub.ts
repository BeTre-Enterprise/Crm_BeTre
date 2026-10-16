import {
  Component,
  computed,
  effect,
  ElementRef,
  HostListener,
  inject,
  signal,
  viewChild,
} from '@angular/core';

import { TutorialService } from '@core/tutorials/tutorial.service';
import type { TutorialDefinition } from '@core/tutorials/tutorial.models';

interface TutorialBox {
  top: number;
  left: number;
  width: number;
  height: number;
}

interface TutorialPosition {
  top: number;
  left: number;
}

@Component({
  selector: 'app-tutorial-hub',
  templateUrl: './tutorial-hub.html',
  styleUrl: './tutorial-hub.scss',
})
export class TutorialHub {
  protected readonly tutorials = inject(TutorialService);

  private readonly panelRef = viewChild<ElementRef<HTMLElement>>('panelRef');
  private readonly spotlightState = signal<TutorialBox | null>(null);
  private readonly positionState = signal<TutorialPosition | null>(null);
  private readonly positionReadyState = signal(false);

  protected readonly spotlight = this.spotlightState.asReadonly();
  protected readonly position = this.positionState.asReadonly();
  protected readonly positionReady = this.positionReadyState.asReadonly();
  protected readonly groups = computed(() => {
    const grouped = new Map<TutorialDefinition['category'], TutorialDefinition[]>();
    for (const tutorial of this.tutorials
      .availableTutorials()
      .filter((item) => item.id !== 'onboarding')) {
      const current = grouped.get(tutorial.category) ?? [];
      current.push(tutorial);
      grouped.set(tutorial.category, current);
    }
    return Array.from(grouped.entries()).map(([category, items]) => ({ category, items }));
  });

  constructor() {
    effect(() => {
      const step = this.tutorials.currentStep();
      const tour = this.tutorials.activeTour();
      this.spotlightState.set(null);
      this.positionState.set(null);
      this.positionReadyState.set(!tour || !step?.selector || step.placement === 'center');
      window.setTimeout(() => this.refreshPosition(true), 0);
    });
  }

  @HostListener('window:resize')
  @HostListener('window:scroll')
  protected refreshPosition(scrollTarget = false): void {
    const step = this.tutorials.currentStep();
    if (!step?.selector || step.placement === 'center') {
      this.spotlightState.set(null);
      this.positionState.set(null);
      this.positionReadyState.set(true);
      window.setTimeout(() => this.panelRef()?.nativeElement.focus(), 0);
      return;
    }

    const target = this.findVisibleTarget(step.selector);
    if (!target) {
      this.spotlightState.set(null);
      this.positionState.set(null);
      this.positionReadyState.set(true);
      window.setTimeout(() => this.panelRef()?.nativeElement.focus(), 0);
      return;
    }

    if (scrollTarget) {
      target.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'smooth' });
      window.setTimeout(() => this.updateBoxes(target), 180);
      return;
    }

    this.updateBoxes(target);
  }

  @HostListener('document:keydown', ['$event'])
  protected onKeydown(event: KeyboardEvent): void {
    if (!this.tutorials.activeTour() && !this.tutorials.libraryOpen()) return;

    if (event.key === 'Escape') {
      event.preventDefault();
      if (this.tutorials.activeTour()) {
        this.tutorials.dismiss();
      } else {
        this.tutorials.closeLibrary();
      }
    }

    if (event.key === 'ArrowRight' && this.tutorials.activeTour()) {
      event.preventDefault();
      this.tutorials.next();
    }

    if (event.key === 'ArrowLeft' && this.tutorials.activeTour()) {
      event.preventDefault();
      this.tutorials.previous();
    }
  }

  protected start(tutorial: TutorialDefinition): void {
    void this.tutorials.start(tutorial.id);
  }

  protected trackTutorial(_: number, tutorial: TutorialDefinition): string {
    return tutorial.id;
  }

  private findVisibleTarget(selector: string): HTMLElement | null {
    const targets = Array.from(document.querySelectorAll<HTMLElement>(selector));
    return (
      targets.find((target) => {
        const style = getComputedStyle(target);
        const rect = target.getBoundingClientRect();
        return (
          style.display !== 'none' &&
          style.visibility !== 'hidden' &&
          rect.width > 0 &&
          rect.height > 0 &&
          rect.right > 0 &&
          rect.bottom > 0 &&
          rect.left < window.innerWidth &&
          rect.top < window.innerHeight
        );
      }) ?? null
    );
  }

  private updateBoxes(target: HTMLElement): void {
    const rect = target.getBoundingClientRect();
    const padding = 8;
    const spotlight = {
      top: Math.max(8, rect.top - padding),
      left: Math.max(8, rect.left - padding),
      width: Math.min(window.innerWidth - 16, rect.width + padding * 2),
      height: Math.min(window.innerHeight - 16, rect.height + padding * 2),
    };
    this.spotlightState.set(spotlight);

    const panelWidth = Math.min(390, window.innerWidth - 24);
    const panelHeight = 280;
    const gap = 14;
    const preferred = this.tutorials.currentStep()?.placement ?? 'auto';
    let top = spotlight.top + spotlight.height + gap;
    let left = spotlight.left;

    if (preferred === 'top' || top + panelHeight > window.innerHeight - 12) {
      top = spotlight.top - panelHeight - gap;
    }
    if (preferred === 'right') {
      top = spotlight.top;
      left = spotlight.left + spotlight.width + gap;
    }
    if (preferred === 'left') {
      top = spotlight.top;
      left = spotlight.left - panelWidth - gap;
    }

    top = Math.max(12, Math.min(top, window.innerHeight - panelHeight - 12));
    left = Math.max(12, Math.min(left, window.innerWidth - panelWidth - 12));
    this.positionState.set({ top, left });
    this.positionReadyState.set(true);
    window.setTimeout(() => this.panelRef()?.nativeElement.focus(), 0);
  }
}
