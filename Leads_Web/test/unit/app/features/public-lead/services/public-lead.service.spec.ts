import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';

import { ApiApiService } from '@core/api/generated';

import { PublicLeadService } from '@features/public-lead/services/public-lead.service';

describe('PublicLeadService', () => {
  it('posts the public lead payload through generated API client', () => {
    const api = {
      createLead: vi.fn().mockReturnValue(of({ id: 'lead-1' })),
    };

    TestBed.configureTestingModule({
      providers: [{ provide: ApiApiService, useValue: api }],
    });

    const service = TestBed.inject(PublicLeadService);
    const payload = {
      name: 'Maria',
      email: 'maria@empresa.com',
      message: 'Quero falar com a BeTre.',
      consentAccepted: true,
      captchaToken: 'captcha',
    };

    service.createLead(payload).subscribe((response) => {
      expect(response.id).toBe('lead-1');
    });

    expect(api.createLead).toHaveBeenCalledWith({ body: payload });
  });
});
