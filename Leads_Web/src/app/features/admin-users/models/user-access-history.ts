import type { AuditLogDto } from '@features/audit/models/audit-logs.models';

import { roleLabel, type UserAccessEvent } from './admin-users.models';

/**
 * Traduz entradas de auditoria em frases sobre o acesso.
 *
 * O `AuditLog` é registro técnico e de compliance: guarda before/after, IP, request id,
 * trace. Serve para reconstituir um incidente, não para um administrador entender o que
 * aconteceu com uma conta. Jogar o JSON cru numa tela de administração é oferecer o dump
 * e chamar de histórico — e ainda expõe campo técnico onde ninguém pediu.
 *
 * Aqui fica só o que mudou no acesso: papéis, status, convite. O que não muda acesso
 * (renomear, corrigir e-mail) some da lista — continua na auditoria, que é onde mora.
 */
export function toAccessEvents(logs: readonly AuditLogDto[]): readonly UserAccessEvent[] {
  return logs
    .map((log) => toAccessEvent(log))
    .filter((event): event is UserAccessEvent => event !== null);
}

function toAccessEvent(log: AuditLogDto): UserAccessEvent | null {
  const summary = summarize(log);
  if (!summary) return null;

  return {
    id: log.id,
    occurredAt: log.occurredAt,
    actorEmail: log.actorEmail ?? null,
    summary: summary.text,
    tone: summary.tone,
  };
}

function summarize(log: AuditLogDto): { text: string; tone: UserAccessEvent['tone'] } | null {
  switch (log.action) {
    case 'UserCreate':
      return {
        text: `Convite enviado com ${rolePhrase(rolesOf(log.newValuesJson))}.`,
        tone: 'info',
      };

    case 'UserActivate':
      return { text: 'Acesso reativado.', tone: 'success' };

    case 'UserDeactivate':
      return {
        text: 'Acesso desativado. Histórico e responsabilidades preservados.',
        tone: 'warning',
      };

    case 'UserResetPassword':
      return {
        text: 'Acesso reemitido: link de uso único enviado e sessões abertas encerradas.',
        tone: 'warning',
      };

    case 'UserUpdate':
      return roleChange(log);

    default:
      return null;
  }
}

/**
 * Só entra na lista quando os papéis realmente mudaram.
 *
 * `UserUpdate` também cobre renomear e corrigir e-mail. Registrar isso como evento de
 * acesso enche o histórico de linhas que não respondem à pergunta que a tela faz — quem
 * podia o quê, e desde quando.
 */
function roleChange(log: AuditLogDto): { text: string; tone: UserAccessEvent['tone'] } | null {
  const before = rolesOf(log.oldValuesJson);
  const after = rolesOf(log.newValuesJson);

  if (before.length === 0 && after.length === 0) return null;
  if (before.join(',') === after.join(',')) return null;

  const gainedAdmin = !before.includes('Admin') && after.includes('Admin');
  const lostAdmin = before.includes('Admin') && !after.includes('Admin');

  return {
    text: `Papéis alterados de ${rolePhrase(before)} para ${rolePhrase(after)}.`,
    tone: gainedAdmin ? 'danger' : lostAdmin ? 'warning' : 'info',
  };
}

function rolesOf(json: string | null | undefined): readonly string[] {
  if (!json) return [];

  try {
    const parsed: unknown = JSON.parse(json);
    const roles =
      (parsed as { Roles?: unknown; roles?: unknown })?.Roles ??
      (parsed as { roles?: unknown })?.roles;

    return Array.isArray(roles)
      ? roles.filter((role): role is string => typeof role === 'string').sort()
      : [];
  } catch {
    // Payload que não é JSON não vira erro de tela: a linha simplesmente não descreve
    // mudança de papel, e o resto do histórico continua legível.
    return [];
  }
}

function rolePhrase(roles: readonly string[]): string {
  if (roles.length === 0) return 'nenhum papel';
  return roles.map(roleLabel).join(', ');
}
