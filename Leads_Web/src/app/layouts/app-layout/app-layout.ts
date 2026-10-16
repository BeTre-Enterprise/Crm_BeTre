import { Component, HostListener, computed, effect, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { TutorialService } from '@core/tutorials/tutorial.service';
import { QuickCreateDrawer } from '@features/quick-create/components/quick-create-drawer';
import { QuickCreateService } from '@features/quick-create/quick-create.service';
import { AppHeader } from '@shared/ui/header/app-header';
import { AppSidebar } from '@shared/ui/sidebar/app-sidebar';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';
import { TutorialHub } from '@shared/ui/tutorial-hub/tutorial-hub';

@Component({
  selector: 'app-layout',
  imports: [AppHeader, AppSidebar, OverlayHost, QuickCreateDrawer, RouterOutlet, TutorialHub],
  templateUrl: './app-layout.html',
  styleUrl: './app-layout.scss',
})
export class AppLayout {
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly tutorials = inject(TutorialService);
  protected readonly quickCreate = inject(QuickCreateService);

  protected readonly sidebarOpen = signal(false);
  protected readonly sidebarCollapsed = signal(false);
  private readonly sidebarPreferenceKey = computed(() => {
    const user = this.auth.user();
    return `betre:sidebar-collapsed:${user?.id || user?.email || 'default'}`;
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.closeSidebar();
      });

    effect(() => {
      this.sidebarCollapsed.set(localStorage.getItem(this.sidebarPreferenceKey()) === 'true');
    });

    effect(() => {
      if (this.isAuthenticated() && this.auth.user()) {
        this.tutorials.considerAutoStart();
      }
    });
  }

  /**
   * `Escape` global cobre o caso em que o foco não está dentro do drawer; quando está, é a
   * armadilha de foco que interrompe o evento e chama isto pelo `(dismissed)`.
   */
  @HostListener('document:keydown.escape')
  protected closeSidebar(): void {
    this.sidebarOpen.set(false);
  }

  protected openSidebar(): void {
    this.sidebarOpen.set(true);
  }

  protected toggleSidebarCollapsed(): void {
    this.sidebarCollapsed.update((collapsed) => {
      const next = !collapsed;
      localStorage.setItem(this.sidebarPreferenceKey(), String(next));
      return next;
    });
  }

  private isAuthenticated(): boolean {
    const status = (this.auth as { status?: () => string }).status;
    return typeof status === 'function' ? status() === 'authenticated' : this.auth.user() !== null;
  }
}
