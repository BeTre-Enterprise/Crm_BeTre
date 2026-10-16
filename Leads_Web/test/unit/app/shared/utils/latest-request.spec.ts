import { DestroyRef, Injector, runInInjectionContext } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';

import { LatestRequest } from '@shared/utils/latest-request';

describe('LatestRequest', () => {
  function create<T>(handle: (value: T) => void): LatestRequest<T> {
    const injector = TestBed.inject(Injector);
    return runInInjectionContext(
      injector,
      () => new LatestRequest<T>(TestBed.inject(DestroyRef), handle),
    );
  }

  it('ignores the answer of a request that was superseded', () => {



    const seen: string[] = [];
    const first = new Subject<string>();
    const second = new Subject<string>();
    const request = create<string>((value) => seen.push(value));

    request.run(() => first);
    request.run(() => second);

    second.next('filtro novo');
    first.next('filtro antigo');

    expect(seen).toEqual(['filtro novo']);
  });

  it('delivers the answer while nothing supersedes it', () => {
    const seen: string[] = [];
    const only = new Subject<string>();
    const request = create<string>((value) => seen.push(value));

    request.run(() => only);
    only.next('resultado');

    expect(seen).toEqual(['resultado']);
  });
});
