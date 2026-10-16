import { Injectable } from '@angular/core';
import { AbstractControl, FormGroup, ValidationErrors } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';

import { normalizeApiError } from './api-error-normalizer';
import type { NormalizedApiError } from './api-error.model';

@Injectable({ providedIn: 'root' })
export class FormErrorMapper {
  applyApiError(form: FormGroup, error: unknown): string | null {
    const normalized = error instanceof HttpErrorResponse ? normalizeApiError(error) : error;

    if (!isNormalizedApiError(normalized)) {
      return 'Ocorreu um erro inesperado.';
    }

    let mapped = 0;

    for (const fieldError of normalized.fieldErrors) {
      const control = findControl(form, fieldError.field);

      if (!control) {
        continue;
      }

      setApiError(control, fieldError.message);
      mapped++;
    }

    if (mapped > 0) {
      return null;
    }

    return normalized.message;
  }

  getApiError(control: AbstractControl | null): string | null {
    return (control?.errors?.['api'] as string | undefined) ?? null;
  }
}

function findControl(form: FormGroup, field: string): AbstractControl | null {
  const normalizedField = field.trim();

  if (!normalizedField) {
    return null;
  }

  const lastSegment = normalizedField.split('.').at(-1) ?? normalizedField;
  const controls = Object.keys(form.controls);
  const caseInsensitiveMatch = controls.find(
    (name) => name.toLowerCase() === normalizedField.toLowerCase(),
  );
  const lastSegmentMatch = controls.find(
    (name) => name.toLowerCase() === lastSegment.toLowerCase(),
  );

  return (
    form.get(normalizedField) ??
    form.get(lastSegment) ??
    form.get(toCamelCase(normalizedField)) ??
    form.get(toPascalCase(normalizedField)) ??
    (caseInsensitiveMatch ? form.get(caseInsensitiveMatch) : null) ??
    (lastSegmentMatch ? form.get(lastSegmentMatch) : null)
  );
}

function setApiError(control: AbstractControl, message: string): void {
  const currentErrors: ValidationErrors = control.errors ?? {};
  control.setErrors({ ...currentErrors, api: message });
  control.markAsTouched();
}

function toCamelCase(value: string): string {
  return value.charAt(0).toLowerCase() + value.slice(1);
}

function toPascalCase(value: string): string {
  return value.charAt(0).toUpperCase() + value.slice(1);
}

function isNormalizedApiError(value: unknown): value is NormalizedApiError {
  return (
    typeof value === 'object' && value !== null && 'fieldErrors' in value && 'message' in value
  );
}
