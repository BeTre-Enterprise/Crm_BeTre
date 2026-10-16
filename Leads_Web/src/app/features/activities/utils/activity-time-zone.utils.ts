interface ZonedParts {
  year: number;
  month: number;
  day: number;
  hour: number;
  minute: number;
  second: number;
}

const formatterCache = new Map<string, Intl.DateTimeFormat>();

export function utcToZonedInput(
  value: string | null | undefined,
  timeZone: string,
): string {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';

  const parts = zonedParts(date, timeZone);
  return `${parts.year}-${pad(parts.month)}-${pad(parts.day)}T${pad(parts.hour)}:${pad(parts.minute)}`;
}

export function zonedInputToUtc(value: string, timeZone: string): string | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/.exec(value);
  if (!match) return null;

  const desiredWallTime = Date.UTC(
    Number(match[1]),
    Number(match[2]) - 1,
    Number(match[3]),
    Number(match[4]),
    Number(match[5]),
  );
  let candidate = desiredWallTime;

  // A second pass handles offset changes around daylight-saving transitions.
  for (let iteration = 0; iteration < 2; iteration += 1) {
    const rendered = zonedParts(new Date(candidate), timeZone);
    const renderedWallTime = Date.UTC(
      rendered.year,
      rendered.month - 1,
      rendered.day,
      rendered.hour,
      rendered.minute,
      rendered.second,
    );
    candidate -= renderedWallTime - desiredWallTime;
  }

  return new Date(candidate).toISOString();
}

export function zonedDateRangeUtc(
  from: string | null | undefined,
  to: string | null | undefined,
  timeZone: string,
): { from: string | null; to: string | null } {
  return {
    from: from ? zonedInputToUtc(`${from}T00:00`, timeZone) : null,
    to: to ? endOfZonedDayUtc(to, timeZone) : null,
  };
}

export function zonedDateKey(value: string | Date, timeZone: string): string {
  const date = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const parts = zonedParts(date, timeZone);
  return `${parts.year}-${pad(parts.month)}-${pad(parts.day)}`;
}

export function zonedHour(value: string | Date, timeZone: string): number {
  const date = value instanceof Date ? value : new Date(value);
  return Number.isNaN(date.getTime()) ? -1 : zonedParts(date, timeZone).hour;
}

export function zonedTimeLabel(value: string | Date, timeZone: string): string {
  const date = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(date.getTime())) return '--:--';
  return new Intl.DateTimeFormat('pt-BR', {
    hour: '2-digit',
    minute: '2-digit',
    timeZone,
  }).format(date);
}

export function zonedDateLabel(value: string | Date, timeZone: string): string {
  const date = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(date.getTime())) return 'Sem prazo';
  return new Intl.DateTimeFormat('pt-BR', {
    day: '2-digit',
    month: '2-digit',
    year: '2-digit',
    timeZone,
  }).format(date);
}

export function todayDateParam(timeZone: string, now = new Date()): string {
  return zonedDateKey(now, timeZone);
}

export function shiftMonth(dateParam: string, months: number): string {
  const [year, month, day] = dateParam.split('-').map(Number);
  const date = new Date(Date.UTC(year, month - 1 + months, day));
  return `${date.getUTCFullYear()}-${pad(date.getUTCMonth() + 1)}-${pad(date.getUTCDate())}`;
}

function endOfZonedDayUtc(value: string, timeZone: string): string | null {
  const [year, month, day] = value.split('-').map(Number);
  if (!year || !month || !day) return null;
  const nextDay = new Date(Date.UTC(year, month - 1, day + 1));
  const nextDate = `${nextDay.getUTCFullYear()}-${pad(nextDay.getUTCMonth() + 1)}-${pad(nextDay.getUTCDate())}`;
  const exclusiveEnd = zonedInputToUtc(`${nextDate}T00:00`, timeZone);
  return exclusiveEnd ? new Date(new Date(exclusiveEnd).getTime() - 1).toISOString() : null;
}

function zonedParts(date: Date, timeZone: string): ZonedParts {
  let formatter = formatterCache.get(timeZone);
  if (!formatter) {
    formatter = new Intl.DateTimeFormat('en-CA', {
      timeZone,
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
      hourCycle: 'h23',
    });
    formatterCache.set(timeZone, formatter);
  }

  const values = Object.fromEntries(
    formatter
      .formatToParts(date)
      .filter((part) => part.type !== 'literal')
      .map((part) => [part.type, Number(part.value)]),
  );
  return values as unknown as ZonedParts;
}

function pad(value: number): string {
  return String(value).padStart(2, '0');
}
