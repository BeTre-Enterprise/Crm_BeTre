import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService } from '@core/users/users-lookup.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';

import { EstimatesService } from '@features/estimates/services/estimates.service';
import { EstimatesListPage } from '@features/estimates/pages/estimates-list/estimates-list';
import { authStub } from '@testing/auth-stub';

describe('EstimatesListPage', () => {
  let fixture: ComponentFixture<EstimatesListPage>;
  let estimates: { search: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    estimates = {
      search: vi.fn().mockReturnValue(
        of({
          total: 1,
          items: [
            {
              id: 'estimate-1',
              version: 1,
              status: 'Draft',
              opportunityId: 'opp-1',
              totalHours: 40,
              totalCost: 4000,
              finalPrice: 5200,
              currency: 'BRL',
              createdAt: '2026-05-12T10:00:00Z',
            },
          ],
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [EstimatesListPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({ status: 'Draft' })), snapshot: {} },
        },
        { provide: EstimatesService, useValue: estimates },
        {
          provide: OpportunitiesService,
          useValue: {
            search: () => of({ items: [{ id: 'opp-1', ownerUserId: 'owner-1' }] }),
          },
        },
        {
          provide: UsersLookupService,
          useValue: {
            getOwnerOptions: () =>
              of([{ id: 'owner-1', label: 'Maria Comercial', email: '', roles: [] }]),
          },
        },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: ['estimates.read', 'estimates.write'] }),
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EstimatesListPage);
    fixture.detectChanges();
  });

  it('should render estimates list with pricing summary columns', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Estimativas');
    expect(text).toContain('Rascunho');
    expect(text).toContain('40h');
    expect(estimates.search).toHaveBeenCalledWith(expect.objectContaining({ status: 'Draft' }));
  });
});
