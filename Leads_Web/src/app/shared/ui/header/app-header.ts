import {
  Component,
  DestroyRef,
  EventEmitter,
  HostListener,
  Output,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map, startWith } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { MAIN_NAVIGATION } from '@core/navigation/main-navigation';
import { TutorialService } from '@core/tutorials/tutorial.service';
import { CommandPalette } from '@features/global-search/components/command-palette/command-palette';
import { HeaderNotificationBell } from '@features/notifications/components/header-notification-bell/header-notification-bell';
import { APP_BRANDING } from '@shared/branding/app-branding';

function breadcrumbSuffix(url: string, baseRoute: string): string[] {
  const path = url.split('?')[0];
  const suffix = path.slice(baseRoute.length).split('/').filter(Boolean);
  if (suffix.length === 0 || suffix[0] === 'board') return [];
  if (suffix[0] === 'my-agenda') return ['Minha agenda'];
  if (suffix[0] === 'new') return ['Criar'];
  if (suffix[1] === 'edit') return ['Editar'];
  return ['Detalhe'];
}

@Component({
  selector: 'app-header',
  imports: [CommandPalette, HeaderNotificationBell, RouterLink],
  templateUrl: './app-header.html',
  styleUrl: './app-header.scss',
})
export class AppHeader {
  protected readonly branding = APP_BRANDING;
  @Output() readonly menuToggle = new EventEmitter<void>();

  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);
  protected readonly tutorials = inject(TutorialService);

  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd),
      map((e) => e.url),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );

  protected readonly breadcrumb = computed(() => {
    const url = this.currentUrl();
    if (url.startsWith('/app/settings')) {
      return { group: 'Conta', pages: ['Configurações'] };
    }
    if (url.startsWith('/app/profile')) {
      return { group: 'Você', pages: ['Perfil'] };
    }

    const allItems = MAIN_NAVIGATION.flatMap((g) =>
      g.items.map((item) => ({ group: g.label, item })),
    ).sort((a, b) => b.item.route.length - a.item.route.length);

    for (const { group, item } of allItems) {
      if (item.route.length > 4 && url.startsWith(item.route)) {
        return { group, pages: [item.label, ...breadcrumbSuffix(url, item.route)] };
      }
    }
    return { group: '', pages: [] as string[] };
  });

  protected readonly initials = computed(() => {
    const name = this.auth.user()?.name ?? this.auth.user()?.email ?? '?';
    return name
      .split(' ')
      .slice(0, 2)
      .map((n) => n[0] ?? '')
      .join('')
      .toUpperCase();
  });

  protected readonly paletteOpen = signal(false);
  protected readonly profileMenuOpen = signal(false);

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        this.profileMenuOpen.set(false);
        this.closePalette();
      });
  }

  @HostListener('document:keydown', ['$event'])
  handleGlobalKey(event: KeyboardEvent): void {
    const target = event.target as HTMLElement;
    const inInput =
      target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.isContentEditable;
    // Dois atalhos para a mesma paleta: `/` porque já era o daqui, e `Ctrl/Cmd+K` porque é
    // o que a mão de quem usa outras ferramentas tenta primeiro. Ambos aparecem na tela — o
    // rótulo do botão mostra `Ctrl K`, e a paleta aberta lembra as setas e o `Esc`.
    const palette =
      (event.key === '/' && !inInput && !event.ctrlKey && !event.metaKey && !event.altKey) ||
      (event.key.toLocaleLowerCase('en') === 'k' && (event.ctrlKey || event.metaKey));

    if (palette) {
      event.preventDefault();
      this.openPalette();
    }
    if (event.key === 'Escape' && this.profileMenuOpen()) {
      this.profileMenuOpen.set(false);
    }
    if (event.key === '?' && !inInput && !event.ctrlKey && !event.metaKey && !event.altKey) {
      event.preventDefault();
      this.tutorials.openLibrary();
    }
  }

  @HostListener('document:click', ['$event'])
  handleDocumentClick(event: MouseEvent): void {
    const target = event.target as Element;
    if (!target.closest('.app-header__profile')) {
      this.profileMenuOpen.set(false);
    }
  }

  protected openPalette(): void {
    this.profileMenuOpen.set(false);
    this.paletteOpen.set(true);
  }

  protected closePalette(): void {
    this.paletteOpen.set(false);
  }

  protected toggleProfileMenu(): void {
    this.paletteOpen.set(false);
    this.profileMenuOpen.update((open) => !open);
  }

  protected openTutorials(): void {
    this.profileMenuOpen.set(false);
    this.paletteOpen.set(false);
    this.tutorials.openLibrary();
  }

  protected openMobileMenu(): void {
    this.menuToggle.emit();
  }

  protected logout(): void {
    this.profileMenuOpen.set(false);
    this.auth.logout();
  }
}
