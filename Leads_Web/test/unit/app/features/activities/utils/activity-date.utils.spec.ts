import { dateParam, isActivityOverdue, parseDateParam, weekStartFor } from '@features/activities/utils/activity-date.utils';

describe('activity date utils', () => {
  it('calculates monday as week start', () => {
    expect(dateParam(weekStartFor(new Date(2026, 4, 31)))).toBe('2026-05-25');
  });

  it('parses local date params safely', () => {
    expect(dateParam(parseDateParam('2026-05-26')!)).toBe('2026-05-26');
    expect(parseDateParam('invalid')).toBeNull();
  });

  it('detects overdue open activities only', () => {
    const now = new Date('2026-05-26T12:00:00Z').getTime();

    expect(isActivityOverdue({ status: 'Open', dueAt: '2026-05-26T11:00:00Z' }, now)).toBe(true);
    expect(isActivityOverdue({ status: 'Done', dueAt: '2026-05-26T11:00:00Z' }, now)).toBe(false);
  });
});
