import { Component, EventEmitter, Input, Output, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { DomSanitizer, type SafeHtml } from '@angular/platform-browser';
import { filter, map, startWith } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { getVisibleNavigationGroups } from '@core/navigation/main-navigation';
import { QuickCreateMenu } from '@features/quick-create/components/quick-create-menu';
import { BetreLogo } from '@shared/ui/betre-logo/betre-logo';
import { APP_BRANDING } from '@shared/branding/app-branding';

@Component({
  selector: 'app-sidebar',
  imports: [BetreLogo, QuickCreateMenu, RouterLink],
  templateUrl: './app-sidebar.html',
  styleUrl: './app-sidebar.scss',
})
export class AppSidebar {
  protected readonly branding = APP_BRANDING;
  @Input() collapsed = false;
  @Output() readonly collapseToggle = new EventEmitter<void>();

  private readonly sanitizer = inject(DomSanitizer);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  /**
   * Só os grupos que a pessoa fechou. Ausente significa aberto.
   *
   * Antes, os três ids vinham escritos aqui. Um grupo novo nascia fora da lista e dependia do
   * `?? true` para abrir — o registro dizia uma coisa e o comportamento dependia de outra.
   */
  protected readonly closedGroups = signal<ReadonlySet<string>>(new Set());
  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects.split('?')[0]),
      startWith(this.router.url.split('?')[0]),
    ),
    { initialValue: this.router.url.split('?')[0] },
  );

  protected readonly groups = computed(() => getVisibleNavigationGroups(this.auth.user()));

  protected readonly initials = computed(() => {
    const name = this.auth.user()?.name ?? this.auth.user()?.email ?? '?';
    return name
      .split(' ')
      .slice(0, 2)
      .map((n) => n[0] ?? '')
      .join('')
      .toUpperCase();
  });

  protected safeIcon(icon: string): SafeHtml {
    return this.sanitizer.bypassSecurityTrustHtml(icon);
  }

  protected isActive(route: string): boolean {
    const url = this.currentUrl();
    if (route === '/app/opportunities/board') {
      return url.startsWith(route);
    }
    if (route === '/app/opportunities') {
      return url.startsWith(route) && !url.startsWith('/app/opportunities/board');
    }
    return url === route || url.startsWith(`${route}/`);
  }

  protected toggleCollapsed(): void {
    this.collapseToggle.emit();
  }

  protected isGroupOpen(groupId: string): boolean {
    return this.collapsed || !this.closedGroups().has(groupId);
  }

  protected toggleGroup(groupId: string): void {
    if (this.collapsed) return;
    this.closedGroups.update((closed) => {
      const next = new Set(closed);
      if (!next.delete(groupId)) next.add(groupId);
      return next;
    });
  }
}
