import { Component, DestroyRef, HostListener, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { catchError, filter, finalize, forkJoin, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { NotificationItem } from '../notification-item/notification-item';
import type { Notification, NotificationGroup } from '../../models/notifications.models';
import { groupNotifications, notificationBelongsToUser } from '../../models/notifications.models';
import { NotificationsService } from '../../services/notifications.service';

@Component({
  selector: 'app-header-notification-bell',
  imports: [ErrorState, LoadingState, NotificationItem, RouterLink],
  templateUrl: './header-notification-bell.html',
  styleUrl: './header-notification-bell.scss',
})
export class HeaderNotificationBell {
  private readonly notifications = inject(NotificationsService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly open = signal(false);
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly items = signal<Notification[]>([]);
  protected readonly unreadCount = signal(0);
  protected readonly markingReadId = signal<string | null>(null);
  protected readonly markingAll = signal(false);

  /**
   * O que o popover mostra: as causas, não os avisos.
   *
   * Três notificações da mesma proposta ocupariam três linhas dizendo a mesma coisa. O grupo
   * assume a severidade mais grave de todos — agrupar não pode esconder o que é crítico.
   */
  protected readonly groups = signal<readonly NotificationGroup[]>([]);

  constructor() {
    this.load(false);
    this.notifications.refreshed$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.load(false));
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.close());
  }

  @HostListener('document:keydown.escape')
  protected closeOnEscape(): void {
    this.open.set(false);
  }

  @HostListener('document:click', ['$event'])
  protected closeOnOutsideClick(event: MouseEvent): void {
    if (!this.open()) return;

    const target = event.target as Element | null;
    if (target && !target.closest('.notification-bell')) {
      this.close();
    }
  }

  protected toggle(): void {
    this.open.update((current) => !current);

    if (this.open()) {
      this.load(true);
    }
  }

  protected refresh(): void {
    this.load(true);
  }

  protected markAllRead(): void {
    if (this.unreadCount() === 0 || this.markingAll()) return;

    this.markingAll.set(true);
    this.notifications
      .markAllRead()
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível atualizar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => this.markingAll.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (!result) return;
        this.toasts.success('Notificações lidas', 'O sino foi zerado.');
        this.load(false);
      });
  }

  protected markRead(notification: Notification): void {
    if (!notification.id || notification.isRead) return;

    this.markingReadId.set(notification.id);
    this.notifications
      .markRead(notification.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível atualizar', 'Tente marcar a notificação novamente.');
          return of(null);
        }),
        finalize(() => this.markingReadId.set(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.toasts.success('Notificação lida', 'O lembrete foi marcado como lido.');
        this.items.update((items) =>
          items.map((item) => (item.id === updated.id ? updated : item)),
        );
        this.load(false);
      });
  }

  protected close(): void {
    this.open.set(false);
  }

  private load(showLoading: boolean): void {
    if (showLoading) {
      this.loading.set(true);
    }

    this.errorMessage.set('');
    forkJoin({
      // O preview mostra o que ainda pede algo. A página completa é quem mostra o histórico
      // — o popover é pequeno demais para servir aos dois propósitos.
      list: this.notifications.list({ page: 1, pageSize: 6, isRead: false }),
      unread: this.notifications.unreadCount(),
    })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar notificações.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (!result) return;
        const userId = this.auth.user()?.id;
        const items = (result.list.items ?? []).filter((item) =>
          notificationBelongsToUser(item, userId),
        );

        this.items.set(items);
        this.groups.set(groupNotifications(items));

        // O badge usa o `total` do servidor, não o tamanho da página: contar os itens
        // carregados faria o sino dizer "6" para quem tem sessenta não lidas.
        this.unreadCount.set(result.unread.total ?? result.unread.items?.length ?? 0);
      });
  }
}
