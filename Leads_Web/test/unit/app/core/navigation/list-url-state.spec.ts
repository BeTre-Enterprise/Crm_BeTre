import { convertToParamMap, type ParamMap } from '@angular/router';

import {
  DEFAULT_PAGE_SIZE,
  MAX_PAGE_SIZE,
  internalReturnUrl,
  pageFromUrl,
  pageSizeFromUrl,
  sortFromUrl,
} from '@core/navigation/list-url-state';

function url(params: Record<string, string>): ParamMap {
  return convertToParamMap(params);
}

describe('list url state', () => {
  describe('page', () => {
    it('reads the page a link carries', () => {
      expect(pageFromUrl(url({ page: '3' }))).toBe(3);
    });

    it('falls back to the first page when the URL says something that is not a page', () => {


      for (const hostile of ['abc', '', '0', '-2', '1.5', 'Infinity', 'NaN']) {
        expect(pageFromUrl(url({ page: hostile }))).toBe(1);
      }
    });

    it('falls back when the parameter is absent', () => {
      expect(pageFromUrl(url({}))).toBe(1);
    });
  });

  describe('page size', () => {
    it('reads the size a link carries', () => {
      expect(pageSizeFromUrl(url({ pageSize: '50' }))).toBe(50);
    });

    it('never lets a URL ask for the whole table', () => {


      expect(pageSizeFromUrl(url({ pageSize: '999999' }))).toBe(MAX_PAGE_SIZE);
    });

    it('falls back to the default the list chose', () => {
      expect(pageSizeFromUrl(url({ pageSize: 'todas' }))).toBe(DEFAULT_PAGE_SIZE);
      expect(pageSizeFromUrl(url({}), 25)).toBe(25);
    });
  });

  describe('sort', () => {
    const columns = ['name', 'createdAt'] as const;
    const fallback = { sortBy: 'createdAt', sortDir: 'desc' } as const;

    it('accepts a column the list really sorts by', () => {
      expect(sortFromUrl(url({ sortBy: 'name', sortDir: 'asc' }), columns, fallback)).toEqual({
        sortBy: 'name',
        sortDir: 'asc',
      });
    });

    it('refuses a column the list does not offer', () => {


      expect(sortFromUrl(url({ sortBy: 'passwordHash' }), columns, fallback).sortBy).toBe(
        'createdAt',
      );
    });

    it('keeps the list default direction instead of forcing ascending', () => {


      expect(sortFromUrl(url({ sortDir: 'qualquer' }), columns, fallback).sortDir).toBe('desc');
    });
  });

  describe('return url', () => {
    it('keeps an internal destination', () => {
      expect(internalReturnUrl('/app/opportunities?page=2')).toBe('/app/opportunities?page=2');
    });

    it('refuses a destination outside the CRM', () => {

      for (const hostile of ['//evil.com', '/\\evil.com', 'https://evil.com', 'evil.com']) {
        expect(internalReturnUrl(hostile)).toBe('/');
      }
    });

    it('falls back when there is no destination', () => {
      expect(internalReturnUrl(null)).toBe('/');
      expect(internalReturnUrl('', '/app/dashboard')).toBe('/app/dashboard');
    });
  });
});
