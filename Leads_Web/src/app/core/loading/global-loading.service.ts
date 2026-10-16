import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class GlobalLoadingService {
  private activeRequests = 0;
  private showTimer: ReturnType<typeof setTimeout> | null = null;
  readonly visible = signal(false);

  start(): void {
    this.activeRequests += 1;
    if (this.activeRequests !== 1 || this.visible()) return;
    this.showTimer = setTimeout(() => this.visible.set(true), 180);
  }

  stop(): void {
    this.activeRequests = Math.max(0, this.activeRequests - 1);
    if (this.activeRequests > 0) return;
    if (this.showTimer) clearTimeout(this.showTimer);
    this.showTimer = null;
    this.visible.set(false);
  }
}
