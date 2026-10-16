import {
  utcToZonedInput,
  zonedDateRangeUtc,
  zonedInputToUtc,
} from '@features/activities/utils/activity-time-zone.utils';

describe('activity time zone utils', () => {
  const timeZone = 'America/Sao_Paulo';

  it('converts a local CRM time to UTC without shifting the intended wall time', () => {
    expect(zonedInputToUtc('2026-06-30T06:00', timeZone)).toBe('2026-06-30T09:00:00.000Z');
  });

  it('restores UTC instants into datetime-local values in the user time zone', () => {
    expect(utcToZonedInput('2026-06-30T09:00:00Z', timeZone)).toBe('2026-06-30T06:00');
  });

  it('builds inclusive UTC boundaries for local date filters', () => {
    expect(zonedDateRangeUtc('2026-06-30', '2026-06-30', timeZone)).toEqual({
      from: '2026-06-30T03:00:00.000Z',
      to: '2026-07-01T02:59:59.999Z',
    });
  });
});
