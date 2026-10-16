import { cleanQueryParams, normalizeQueryValue } from '@shared/utils/query-param.utils';

describe('query-param utils', () => {
  it('normalizes empty filter values to null so Angular removes them from the URL', () => {
    expect(normalizeQueryValue('')).toBeNull();
    expect(normalizeQueryValue(undefined)).toBeNull();
    expect(normalizeQueryValue(null)).toBeNull();
  });

  it('keeps meaningful query param values', () => {
    expect(normalizeQueryValue('sent')).toBe('sent');
    expect(normalizeQueryValue(1)).toBe(1);
    expect(normalizeQueryValue(false)).toBe(false);
  });

  it('cleans a query param object without dropping pagination and sort context', () => {
    expect(
      cleanQueryParams({
        status: '',
        opportunityId: '',
        page: 1,
        pageSize: 20,
        sortBy: 'createdAt',
        sortDir: 'desc',
      }),
    ).toEqual({
      status: null,
      opportunityId: null,
      page: 1,
      pageSize: 20,
      sortBy: 'createdAt',
      sortDir: 'desc',
    });
  });
});
