import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { ToastService } from '@core/services/toast.service';

import { LgpdService } from '@features/lgpd/services/lgpd.service';
import { LgpdAnonymizePage } from '@features/lgpd/pages/lgpd-anonymize/lgpd-anonymize';

describe('LgpdAnonymizePage', () => {
  let service: { anonymize: ReturnType<typeof vi.fn> };

  async function setup(): Promise<ComponentFixture<LgpdAnonymizePage>> {
    TestBed.resetTestingModule();
    service = {
      anonymize: vi.fn().mockReturnValue(
        of({
          anonymized: true,
          emailHash: 'hash',
          reason: 'Solicitacao formal',
          counts: { leads: 1, contacts: 1, activities: 0 },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [LgpdAnonymizePage],
      providers: [
        provideRouter([]),
        { provide: LgpdService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn() } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(LgpdAnonymizePage);
    fixture.detectChanges();
    return fixture;
  }

  it('requires preparation before anonymizing', async () => {
    const fixture = await setup();

    fixture.componentInstance['anonymize']();

    expect(service.anonymize).not.toHaveBeenCalled();
  });

  it('anonymizes after strong confirmation flow', async () => {
    const fixture = await setup();
    const payload = {
      email: 'titular@empresa.com',
      reason: 'Solicitacao formal',
      scope: { leads: true, contacts: true, activities: false },
    };

    fixture.componentInstance['prepare'](payload);
    fixture.componentInstance['anonymize']();
    fixture.detectChanges();

    expect(service.anonymize).toHaveBeenCalledWith(payload);
    expect(fixture.nativeElement.textContent).toContain('Resultado da operação');
    expect(fixture.nativeElement.textContent).toContain('hash');
  });
});
