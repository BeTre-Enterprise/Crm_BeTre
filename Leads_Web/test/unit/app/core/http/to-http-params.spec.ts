import { toHttpParams } from '@core/http/to-http-params';

describe('toHttpParams', () => {
  it('keeps false and zero while skipping null, undefined and empty string', () => {
    const params = toHttpParams({
      query: '',
      page: 0,
      active: false,
      missing: null,
      other: undefined,
    });

    expect(params.get('page')).toBe('0');
    expect(params.get('active')).toBe('false');
    expect(params.has('query')).toBe(false);
    expect(params.has('missing')).toBe(false);
    expect(params.has('other')).toBe(false);
  });

  it('serializes Date and appends arrays', () => {
    const params = toHttpParams({
      from: new Date('2026-05-26T12:00:00.000Z'),
      tags: ['a', 'b'],
    });

    expect(params.get('from')).toBe('2026-05-26T12:00:00.000Z');
    expect(params.getAll('tags')).toEqual(['a', 'b']);
  });
});
