import type {
  NotificationCategory,
  NotificationDto,
  NotificationPreferenceDto,
  NotificationSeverity,
  PagedNotifications,
} from '@core/api/generated';

export type Notification = NotificationDto;
export type NotificationPage = PagedNotifications;
export type { NotificationCategory, NotificationPreferenceDto, NotificationSeverity };

export interface NotificationFilters {
  page?: number;
  pageSize?: number;
  isRead?: boolean | null;
  category?: NotificationCategory | null;
  minSeverity?: NotificationSeverity | null;
  includeResolved?: boolean;
}

export interface NotificationTarget {
  label: string;
  url: string;
}

/**
 * Para onde a notificação leva.
 *
 * A rota vem pronta da API (`actionUrl`), que a monta a partir do catálogo. Antes ela era
 * deduzida aqui do `relatedEntityType`, e a dedução errava justamente onde importava: uma
 * atividade abria a agenda inteira com um filtro, e uma proposta abria a lista de propostas.
 * Quem clica no aviso de uma proposta vencida quer aquela proposta, não a lista onde ela
 * talvez esteja.
 */
export function notificationTarget(notification: Notification): NotificationTarget | null {
  const url = notification.actionUrl?.trim();
  if (!url) {
    return null;
  }

  return { label: notificationActionLabel(notification.type), url };
}

/**
 * O verbo da ação, por tipo.
 *
 * "Abrir" não diz o que a pessoa vai fazer quando abrir. Cada tipo do catálogo tem um
 * próximo passo concreto, e é ele que vai no botão.
 */
export function notificationActionLabel(type?: string | null): string {
  const labels: Record<string, string> = {
    LeadAssigned: 'Triar lead',
    OpportunityAssigned: 'Abrir negócio',
    ActivityDueToday: 'Abrir atividade',
    ActivityOverdue: 'Resolver',
    OpportunityStalled: 'Retomar negócio',
    OpportunityNoNextAction: 'Agendar próximo passo',
    ProposalSent: 'Ver proposta',
    ProposalExpiring: 'Cobrar retorno',
    ProposalExpired: 'Retomar proposta',
    ProposalAccepted: 'Ver proposta',
    ProposalRejected: 'Ver proposta',
    SecuritySessionsRevoked: 'Revisar minha conta',
  };

  return labels[type ?? ''] ?? 'Abrir';
}

export function notificationTypeLabel(type?: string | null): string {
  const labels: Record<string, string> = {
    LeadAssigned: 'Lead atribuído',
    OpportunityAssigned: 'Negócio atribuído',
    ActivityDueToday: 'Atividade de hoje',
    ActivityOverdue: 'Atividade atrasada',
    OpportunityStalled: 'Negócio parado',
    OpportunityNoNextAction: 'Sem próximo passo',
    ProposalSent: 'Proposta enviada',
    ProposalExpiring: 'Proposta vencendo',
    ProposalExpired: 'Proposta vencida',
    ProposalAccepted: 'Proposta aceita',
    ProposalRejected: 'Proposta recusada',
    SecuritySessionsRevoked: 'Sessões encerradas',
  };

  return labels[type ?? ''] ?? type ?? 'Notificação';
}

export const NOTIFICATION_CATEGORY_LABELS: Readonly<
  Record<NotificationCategory, { readonly label: string; readonly hint: string }>
> = {
  Assignment: {
    label: 'Atribuições',
    hint: 'Quando um lead ou negócio passa a ser sua responsabilidade.',
  },
  Agenda: { label: 'Agenda', hint: 'O que vence hoje e o que já venceu na sua agenda.' },
  Pipeline: {
    label: 'Funil',
    hint: 'Negócios parados ou sem próximo passo. A fila de "Minha operação" já mostra isso sem interromper.',
  },
  Commercial: {
    label: 'Comercial',
    hint: 'Resposta do cliente e prazos de proposta.',
  },
  Security: {
    label: 'Segurança',
    hint: 'Avisos sobre a sua própria conta. Não podem ser desligados.',
  },
};

/**
 * A severidade como palavra, não só como cor.
 *
 * O sino é olhado de relance. Uma tarja colorida sem palavra ao lado não diz nada para quem
 * não distingue vermelho de laranja.
 */
export const NOTIFICATION_SEVERITY_LABELS: Readonly<Record<NotificationSeverity, string>> = {
  Info: 'Informativo',
  Warning: 'Atenção',
  Critical: 'Crítico',
};

export const NOTIFICATION_SEVERITY_WEIGHT: Readonly<Record<NotificationSeverity, number>> = {
  Info: 0,
  Warning: 1,
  Critical: 2,
};

/**
 * Um grupo de notificações sobre a mesma causa.
 *
 * Três avisos da mesma proposta ocupam três linhas dizendo a mesma coisa. Agrupar reduz o
 * ruído; o que **não** pode acontecer é o agrupamento esconder a severidade — por isso o
 * grupo assume a mais grave de todas, e não a da primeira.
 */
export interface NotificationGroup {
  readonly key: string;
  readonly primary: Notification;
  readonly items: readonly Notification[];
  readonly unreadCount: number;
  readonly severity: NotificationSeverity;
}

export function groupNotifications(
  notifications: readonly Notification[],
): readonly NotificationGroup[] {
  const groups = new Map<string, Notification[]>();

  for (const notification of notifications) {
    // Sem entidade relacionada não há causa comum a agrupar: cada um vira o próprio grupo.
    const key =
      notification.relatedEntityType && notification.relatedEntityId
        ? `${notification.relatedEntityType}:${notification.relatedEntityId}`
        : `single:${notification.id}`;

    const bucket = groups.get(key);
    if (bucket) {
      bucket.push(notification);
    } else {
      groups.set(key, [notification]);
    }
  }

  return Array.from(groups.entries()).map(([key, items]) => {
    const severity = items.reduce<NotificationSeverity>(
      (worst, item) =>
        NOTIFICATION_SEVERITY_WEIGHT[item.severity ?? 'Info'] > NOTIFICATION_SEVERITY_WEIGHT[worst]
          ? (item.severity ?? 'Info')
          : worst,
      'Info',
    );

    // A representante é a mais grave, e entre iguais a não lida — que é a que ainda pede algo.
    const primary = [...items].sort((a, b) => {
      const bySeverity =
        NOTIFICATION_SEVERITY_WEIGHT[b.severity ?? 'Info'] -
        NOTIFICATION_SEVERITY_WEIGHT[a.severity ?? 'Info'];
      if (bySeverity !== 0) return bySeverity;
      return Number(a.isRead ?? false) - Number(b.isRead ?? false);
    })[0]!;

    return {
      key,
      primary,
      items,
      unreadCount: items.filter((item) => !item.isRead).length,
      severity,
    };
  });
}

export function notificationBelongsToUser(
  notification: Notification,
  userId?: string | null,
): boolean {
  return !notification.userId || !userId || notification.userId === userId;
}
