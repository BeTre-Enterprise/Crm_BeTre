import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DataTableShell } from '@shared/ui/data-table-shell/data-table-shell';
import { PageHeader } from '@shared/ui/page-header/page-header';

import { NotificationItem } from '../../components/notification-item/notification-item';
import type {
  Notification,
  NotificationCategory,
  NotificationGroup,
  NotificationPage,
  NotificationPreferenceDto,
} from '../../models/notifications.models';
import {
  NOTIFICATION_CATEGORY_LABELS,
  groupNotifications,
  notificationBelongsToUser,
} from '../../models/notifications.models';
import { NotificationsService } from '../../services/notifications.service';
import { pageFromUrl, pageSizeFromUrl } from '@core/navigation/list-url-state';

@Component({
  selector: 'app-notifications-list-page',
  imports: [DataTableShell, NotificationItem, PageHeader],
  templateUrl: './notifications-list.html',
  styleUrl: './notifications-list.scss',
})
export class NotificationsListPage {
  private readonly notifications = inject(NotificationsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);
  private readonly toasts = inject(ToastService);

  protected readonly page = signal<NotificationPage | null>(null);
  protected readonly items = signal<Notification[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly markingReadId = signal<string | null>(null);
  protected readonly markingAll = signal(false);

  /**
   * As causas, não os avisos.
   *
   * Três notificações da mesma proposta ocupariam três linhas dizendo a mesma coisa. O grupo
   * assume a severidade mais grave — agrupar reduz ruído, e não pode esconder o que é crítico.
   */
  protected readonly groups = signal<readonly NotificationGroup[]>([]);

  protected readonly preferences = signal<readonly NotificationPreferenceDto[]>([]);
  protected readonly preferencesOpen = signal(false);
  protected readonly savingPreference = signal<NotificationCategory | null>(null);

  protected readonly categoryOptions = Object.entries(NOTIFICATION_CATEGORY_LABELS).map(
    ([value, meta]) => ({ value: value as NotificationCategory, ...meta }),
  );

  protected currentPage = 1;
  protected pageSize = 20;
  protected isRead: boolean | null = null;
  protected category: NotificationCategory | null = null;

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.currentPage = pageFromUrl(params);
      this.pageSize = pageSizeFromUrl(params);
      this.isRead = parseReadFilter(params.get('isRead'));
      this.category = parseCategory(params.get('category'));
      this.load();
    });

    this.loadPreferences();
  }

  protected setReadFilter(value: boolean | null): void {
    this.navigate({ isRead: value, page: 1 });
  }

  protected setCategory(value: NotificationCategory | null): void {
    this.navigate({ category: value, page: 1 });
  }

  protected isCategoryActive(value: NotificationCategory | null): boolean {
    return this.category === value;
  }

  protected categoryLabel(value: NotificationCategory): string {
    return NOTIFICATION_CATEGORY_LABELS[value].label;
  }

  protected goToPage(page: number): void {
    this.navigate({ page });
  }

  protected togglePreferences(): void {
    this.preferencesOpen.update((open) => !open);
  }

  /**
   * Liga ou desliga uma categoria.
   *
   * Categoria obrigatória nem aparece com interruptor: desligar o aviso de que a sessão caiu
   * por suspeita de roubo tiraria justamente o alerta que existe para proteger a conta.
   */
  protected setPreference(preference: NotificationPreferenceDto, isEnabled: boolean): void {
    if (!preference.category || preference.isMandatory) return;

    this.savingPreference.set(preference.category);
    this.notifications
      .setPreference(preference.category, isEnabled)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível salvar', 'Tente novamente em instantes.');
          return of(null);
        }),
        finalize(() => this.savingPreference.set(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.preferences.update((all) =>
          all.map((item) => (item.category === updated.category ? updated : item)),
        );
        this.toasts.success(
          'Preferência salva',
          isEnabled ? 'Você voltará a receber esta categoria.' : 'Esta categoria não avisará mais.',
        );
      });
  }

  protected markAllRead(): void {
    if (this.markingAll()) return;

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
        this.toasts.success(
          'Notificações lidas',
          `${result.updated ?? 0} ${result.updated === 1 ? 'aviso marcado' : 'avisos marcados'}.`,
        );
        this.load();
      });
  }

  private navigate(changes: Record<string, unknown>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        isRead: this.isRead,
        category: this.category,
        page: this.currentPage,
        pageSize: this.pageSize,
        ...changes,
      },
    });
  }

  private loadPreferences(): void {
    this.notifications
      .preferences()
      .pipe(
        catchError(() => of([])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((preferences) => this.preferences.set(preferences));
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
        this.toasts.success('Notificação lida', 'A lista foi atualizada.');
        this.load();
      });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.notifications
      .list({
        page: this.currentPage,
        pageSize: this.pageSize,
        isRead: this.isRead,
        category: this.category,
      })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar notificações.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => {
        this.page.set(page);
        const userId = this.auth.user()?.id;
        const items = (page?.items ?? []).filter((item) => notificationBelongsToUser(item, userId));

        this.items.set(items);
        this.groups.set(groupNotifications(items));
      });
  }
}

function parseReadFilter(value: string | null): boolean | null {
  if (value === 'true') return true;
  if (value === 'false') return false;
  return null;
}

function parseCategory(value: string | null): NotificationCategory | null {
  return value && value in NOTIFICATION_CATEGORY_LABELS ? (value as NotificationCategory) : null;
}
