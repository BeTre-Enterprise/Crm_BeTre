import { HttpParams } from '@angular/common/http';

export type HttpParamValue =
  | string
  | number
  | boolean
  | Date
  | readonly (string | number | boolean | Date)[]
  | null
  | undefined;

export function toHttpParams(values: object): HttpParams {
  let params = new HttpParams();

  for (const [key, rawValue] of Object.entries(values)) {
    if (rawValue === null || rawValue === undefined || rawValue === '') {
      continue;
    }

    const valuesToAppend = Array.isArray(rawValue) ? rawValue : [rawValue];

    for (const value of valuesToAppend) {
      if (value === null || value === undefined || value === '') {
        continue;
      }

      params = params.append(key, serializeParamValue(value));
    }
  }

  return params;
}

function serializeParamValue(value: unknown): string {
  return value instanceof Date ? value.toISOString() : String(value);
}
