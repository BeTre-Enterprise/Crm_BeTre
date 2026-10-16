import { TestBed } from '@angular/core/testing';

import { COMPACT_VIEWPORT_QUERY, ViewportService } from '@core/layout/viewport.service';

describe('ViewportService', () => {
  let listeners: ((event: MediaQueryListEvent) => void)[];

  function stubMatchMedia(matches: boolean): void {
    listeners = [];
    vi.stubGlobal('matchMedia', (query: string) => ({
      matches: query === COMPACT_VIEWPORT_QUERY ? matches : false,
      media: query,
      addEventListener: (_: string, listener: (event: MediaQueryListEvent) => void) =>
        listeners.push(listener),
      removeEventListener: () => undefined,
    }));
  }

  afterEach(() => {
    vi.unstubAllGlobals();
    TestBed.resetTestingModule();
  });

  it('should read the current width on creation', () => {
    stubMatchMedia(true);

    expect(TestBed.inject(ViewportService).isCompact()).toBe(true);
  });

  it('should follow the viewport when it changes', () => {
    stubMatchMedia(false);
    const service = TestBed.inject(ViewportService);

    expect(service.isCompact()).toBe(false);

    listeners.forEach((listener) => listener({ matches: true } as MediaQueryListEvent));

    expect(service.isCompact()).toBe(true);
  });


  it('should default to the wide layout when matchMedia is unavailable', () => {
    vi.stubGlobal('matchMedia', undefined);

    expect(TestBed.inject(ViewportService).isCompact()).toBe(false);
  });
});
