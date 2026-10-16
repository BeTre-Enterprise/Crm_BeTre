import { DestroyRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { ConcurrencyConflictService } from '@core/errors/concurrency-conflict.service';
import type { NormalizedApiError } from '@core/errors/api-error.model';

function conflictError(): NormalizedApiError {
  return {
    status: 409,
    code: 'concurrency_conflict',
    message: 'Registro alterado por outro processo.',
    fieldErrors: [],
    requestId: 'request-id',
    traceId: 'trace-id',
    raw: null,
  };
}

function fakeDestroyRef(): DestroyRef & { destroy: () => void } {
  const callbacks: (() => void)[] = [];
  return {
    onDestroy: (callback: () => void) => {
      callbacks.push(callback);
      return () => undefined;
    },
    destroy: () => callbacks.forEach((callback) => callback()),
  } as DestroyRef & { destroy: () => void };
}

describe('ConcurrencyConflictService', () => {
  beforeEach(() => TestBed.configureTestingModule({}));

  it('should expose the conflict so the user can decide', () => {
    const service = TestBed.inject(ConcurrencyConflictService);

    service.report(conflictError());

    expect(service.conflict()).toMatchObject({
      message: 'Registro alterado por outro processo.',
      requestId: 'request-id',
    });
  });

  it('should reload in place when the screen knows how to refresh itself', () => {
    const service = TestBed.inject(ConcurrencyConflictService);
    const reload = vi.fn();

    service.registerReloader(reload, fakeDestroyRef());
    service.report(conflictError());

    expect(service.conflict()?.canReloadInPlace).toBe(true);

    service.reconcile();

    expect(reload).toHaveBeenCalledOnce();
    expect(service.conflict()).toBeNull();
  });

  it('should keep local edits when the user chooses to continue', () => {
    const service = TestBed.inject(ConcurrencyConflictService);
    const reload = vi.fn();

    service.registerReloader(reload, fakeDestroyRef());
    service.report(conflictError());
    service.keepEditing();

    expect(reload).not.toHaveBeenCalled();
    expect(service.conflict()).toBeNull();
  });

  it('should not inherit the reloader of a destroyed screen', () => {
    const service = TestBed.inject(ConcurrencyConflictService);
    const reload = vi.fn();
    const destroyRef = fakeDestroyRef();

    service.registerReloader(reload, destroyRef);
    destroyRef.destroy();
    service.report(conflictError());

    expect(service.conflict()?.canReloadInPlace).toBe(false);
  });
});
