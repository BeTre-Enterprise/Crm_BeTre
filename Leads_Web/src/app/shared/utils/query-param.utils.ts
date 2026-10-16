import type { Params } from '@angular/router';

type QueryValue = Params[string];

export function normalizeQueryValue(value: QueryValue): QueryValue | null {
  if (value === undefined || value === null || value === '') {
    return null;
  }

  if (Array.isArray(value)) {
    return value.length ? value : null;
  }

  return value;
}

export function cleanQueryParams(params: Params): Params {
  return Object.entries(params).reduce<Params>((acc, [key, value]) => {
    acc[key] = normalizeQueryValue(value);
    return acc;
  }, {});
}
