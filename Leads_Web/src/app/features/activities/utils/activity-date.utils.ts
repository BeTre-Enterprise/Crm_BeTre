import type { ActivityDto } from '../models/activities.models';

export function activityDate(activity: ActivityDto): Date | null {
  const value = activity.dueAt || activity.startAt || activity.occurredAt || activity.createdAt;
  if (!value) return null;

  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? null : date;
}

/**
 * A atividade ainda pode ser trabalhada.
 *
 * `Open` e `InProgress` contam como abertas: alguém ter começado a ligar não encerra nada.
 * `Cancelled` conta como fechada — não vai acontecer, e continuar cobrando seria errado.
 */
export function isActivityOpen(activity: ActivityDto): boolean {
  return activity.status === 'Open' || activity.status === 'InProgress';
}

export function isActivityOverdue(activity: ActivityDto, now = Date.now()): boolean {
  const dueAt = activityDate(activity)?.getTime();
  return isActivityOpen(activity) && dueAt !== undefined && dueAt < now;
}

/**
 * Prioridade alta, como o usuário a declarou.
 *
 * Antes isto era "vence nas próximas 24 horas", o que chamava de prioritária toda atividade
 * do dia seguinte e não distinguia nada — justamente a diferença que o campo existe para
 * registrar. Agora a resposta é o que a pessoa escolheu.
 */
export function isHighPriorityActivity(activity: ActivityDto): boolean {
  return (
    isActivityOpen(activity) && (activity.priority === 'High' || activity.priority === 'Urgent')
  );
}

export function weekStartFor(anchor: Date): Date {
  const day = anchor.getDay();
  const mondayOffset = day === 0 ? -6 : 1 - day;
  const monday = new Date(anchor);
  monday.setDate(anchor.getDate() + mondayOffset);
  monday.setHours(0, 0, 0, 0);
  return monday;
}

export function addDays(date: Date, days: number): Date {
  const next = new Date(date);
  next.setDate(date.getDate() + days);
  next.setHours(0, 0, 0, 0);
  return next;
}

export function isSameDay(date: Date, day: Date): boolean {
  return (
    date.getFullYear() === day.getFullYear() &&
    date.getMonth() === day.getMonth() &&
    date.getDate() === day.getDate()
  );
}

export function parseDateParam(value: string | null): Date | null {
  if (!value) return null;

  const [year, month, day] = value.split('-').map(Number);
  if (!year || !month || !day) return null;

  const date = new Date(year, month - 1, day);
  return Number.isNaN(date.getTime()) ? null : date;
}

export function dateParam(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function weekDays(weekStart: Date): readonly Date[] {
  return Array.from({ length: 7 }, (_, index) => addDays(weekStart, index));
}

export function weekRangeLabel(weekStart: Date): string {
  const end = addDays(weekStart, 6);
  const sameMonth = weekStart.getMonth() === end.getMonth();
  const startLabel = weekStart.toLocaleDateString('pt-BR', {
    day: '2-digit',
    month: sameMonth ? undefined : 'short',
  });
  const endLabel = end.toLocaleDateString('pt-BR', { day: '2-digit', month: 'short' });

  return `${startLabel} - ${endLabel}`;
}
