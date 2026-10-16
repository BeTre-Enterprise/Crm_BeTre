import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { LgpdService } from '@features/lgpd/services/lgpd.service';
import { LgpdRetentionPoliciesPage } from '@features/lgpd/pages/lgpd-retention-policies/lgpd-retention-policies';

describe('LgpdRetentionPoliciesPage', () => {
  let service: { listRetentionPolicies: ReturnType<typeof vi.fn> };

  async function setup(error = false): Promise<ComponentFixture<LgpdRetentionPoliciesPage>> {
    TestBed.resetTestingModule();
    service = {
      listRetentionPolicies: vi.fn().mockReturnValue(
        error
          ? throwError(() => new Error('api'))
          : of([
              {
                entityType: 'Lead',
                dataType: 'PersonalData',
                retentionDays: 365,
                action: 'Anonymize',
                enabled: true,
                source: 'Config',
              },
            ]),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [LgpdRetentionPoliciesPage],
      providers: [provideRouter([]), { provide: LgpdService, useValue: service }],
    }).compileComponents();

    const fixture = TestBed.createComponent(LgpdRetentionPoliciesPage);
    fixture.detectChanges();
    return fixture;
  }

  it('loads retention policies', async () => {
    const fixture = await setup();

    expect(service.listRetentionPolicies).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Lead / PersonalData');
    expect(fixture.nativeElement.textContent).toContain('365 dias');
  });

  it('shows api error', async () => {
    const fixture = await setup(true);

    expect(fixture.nativeElement.textContent).toContain('Não foi possível carregar');
  });
});
