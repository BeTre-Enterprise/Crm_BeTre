import { inject, Injectable } from '@angular/core';
import { Observable, Subject, tap } from 'rxjs';

import type { MarkAllReadResponse } from '@core/api/generated';
// O sino de notificações mora no cabeçalho, então este serviço é carregado no arranque.
// Enquanto as rotas de notificação não tinham `tags` no contrato, elas caíam no serviço
// genérico `ApiApiService` — 235 métodos, 188 kB — e o sino arrastava a API inteira para o
// pacote inicial. Agora são um serviço próprio, de 12 kB.
import { NotificationsApiService } from '@core/api/generated/services/notifications-api.service';

import type {
  Notification,
  NotificationCategory,
  NotificationFilters,
  NotificationPage,
  NotificationPreferenceDto,
} from '../models/notifications.models';

@Injectable({ providedIn: 'root' })
export class NotificationsService {
  private readonly api = inject(NotificationsApiService);
  private readonly refreshSignal = new Subject<void>();

  readonly refreshed$ = this.refreshSignal.asObservable();

  list(filters: NotificationFilters = {}): Observable<NotificationPage> {
    return this.api.listNotifications({
      page: filters.page,
      pageSize: filters.pageSize,
      isRead: filters.isRead ?? undefined,
      category: filters.category ?? undefined,
      minSeverity: filters.minSeverity ?? undefined,

      // Resolvidas ficam fora por padrão: o sino é para o que ainda vale. O registro
      // continua no banco — ele some da lista, não da história.
      includeResolved: filters.includeResolved ?? undefined,
    });
  }

  /**
   * Quantas não lidas existem.
   *
   * Uma página de um item só, pelo `total`: o número do badge precisa ser o total real, e
   * não "quantas couberam na última página que a tela carregou".
   */
  unreadCount(): Observable<NotificationPage> {
    return this.list({ page: 1, pageSize: 1, isRead: false });
  }

  markRead(id: string): Observable<Notification> {
    return this.api.markNotificationRead({ id }).pipe(tap(() => this.refreshSignal.next()));
  }

  /** Marca como lidas, não como resolvidas: "eu vi" não é "já não vale". */
  markAllRead(): Observable<MarkAllReadResponse> {
    return this.api.markAllNotificationsRead({}).pipe(tap(() => this.refreshSignal.next()));
  }

  preferences(): Observable<NotificationPreferenceDto[]> {
    return this.api.listNotificationPreferences({});
  }

  setPreference(
    category: NotificationCategory,
    isEnabled: boolean,
  ): Observable<NotificationPreferenceDto> {
    return this.api
      .setNotificationPreference({ category, body: { isEnabled } })
      .pipe(tap(() => this.refreshSignal.next()));
  }
}
