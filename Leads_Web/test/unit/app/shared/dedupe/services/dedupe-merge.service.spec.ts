import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';

import { DedupeMergeService } from '@shared/dedupe/services/dedupe-merge.service';

describe('DedupeMergeService', () => {
  it('builds the standard merge request', () => {
    const service = TestBed.inject(DedupeMergeService);

    expect(service.buildDefaultRequest('loser-1')).toEqual({
      loserId: 'loser-1',
      fieldStrategy: {
        name: 'preferNonEmpty',
        email: 'preferNonEmpty',
        phone: 'preferNonEmpty',
      },
    });
  });
});
