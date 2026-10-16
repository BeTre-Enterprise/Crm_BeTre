import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { RateCardService } from '@features/rate-card/services/rate-card.service';
import { CurrentRatePanel } from '@features/rate-card/components/current-rate-panel/current-rate-panel';

describe('CurrentRatePanel', () => {
  let fixture: ComponentFixture<CurrentRatePanel>;
  let service: {
    searchLaborRoles: ReturnType<typeof vi.fn>;
    getCurrentRate: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    service = {
      searchLaborRoles: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
      getCurrentRate: vi.fn().mockReturnValue(
        of({
          id: 'rate-1',
          laborRoleId: 'role-1',
          laborRoleName: 'Dev .NET',
          hourlyRate: 180,
          currency: 'BRL',
          validFrom: '2026-01-01T00:00:00Z',
          createdAt: '2026-01-01T00:00:00Z',
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [CurrentRatePanel],
      providers: [{ provide: RateCardService, useValue: service }],
    }).compileComponents();

    fixture = TestBed.createComponent(CurrentRatePanel);
    fixture.detectChanges();
  });

  it('searches current rate', () => {
    fixture.componentInstance['form'].patchValue({
      laborRoleId: 'role-1',
      referenceDate: '2026-05-01',
      currency: 'BRL',
    });

    fixture.componentInstance['search']();

    expect(service.getCurrentRate).toHaveBeenCalledWith('role-1', '2026-05-01', 'BRL');
    expect(fixture.componentInstance['currentRate']()?.laborRoleName).toBe('Dev .NET');
  });

  it('shows not found feedback', () => {
    service.getCurrentRate.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 404 })),
    );
    fixture.componentInstance['form'].patchValue({
      laborRoleId: 'role-1',
      referenceDate: '2026-05-01',
      currency: 'BRL',
    });

    fixture.componentInstance['search']();

    expect(fixture.componentInstance['errorMessage']()).toContain('Nenhum preço vigente');
  });
});
