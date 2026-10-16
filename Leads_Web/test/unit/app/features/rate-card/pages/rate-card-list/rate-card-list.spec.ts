import { provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';

import { RateCardService } from '@features/rate-card/services/rate-card.service';
import { RateCardListPage } from '@features/rate-card/pages/rate-card-list/rate-card-list';
import { authStub } from '@testing/auth-stub';

describe('RateCardListPage', () => {
  let service: {
    searchRates: ReturnType<typeof vi.fn>;
    searchLaborRoles: ReturnType<typeof vi.fn>;
    getCurrentRate: ReturnType<typeof vi.fn>;
  };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;

  async function setup(canWrite = true): Promise<ComponentFixture<RateCardListPage>> {
    TestBed.resetTestingModule();
    queryParams = new BehaviorSubject(convertToParamMap({}));
    service = {
      searchLaborRoles: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
      getCurrentRate: vi.fn().mockReturnValue(of(null)),
      searchRates: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'rate-1',
              laborRoleId: 'role-1',
              laborRoleName: 'Dev .NET',
              hourlyRate: 180,
              currency: 'BRL',
              validFrom: '2026-01-01T00:00:00Z',
              validTo: null,
              createdAt: '2026-01-01T00:00:00Z',
            },
          ],
          total: 1,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [RateCardListPage],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        { provide: RateCardService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: canWrite ? ['catalog.read', 'catalog.write'] : ['catalog.read'] }),
        },
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: queryParams.asObservable(),
            snapshot: { queryParamMap: queryParams.value },
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(RateCardListPage);
    fixture.detectChanges();
    return fixture;
  }

  it('renders rates', async () => {
    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('Dev .NET');
    expect(fixture.nativeElement.textContent).toContain('Vigente');
  });

  it('passes role and reference filters', async () => {
    await setup();
    queryParams.next(
      convertToParamMap({
        laborRoleId: 'role-1',
        currency: 'BRL',
        referenceDate: '2026-05-01',
        status: 'current',
      }),
    );

    expect(service.searchRates).toHaveBeenLastCalledWith(
      expect.objectContaining({ laborRoleId: 'role-1', referenceDate: '2026-05-01' }),
    );
  });

  it('filters rows by visual status', async () => {
    const fixture = await setup();
    queryParams.next(convertToParamMap({ status: 'expired' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Nenhum preço encontrado');
  });

  it('hides write action for read-only users', async () => {
    const fixture = await setup(false);

    expect(fixture.nativeElement.textContent).not.toContain('Novo preço');
  });

  it('shows api error', async () => {
    const fixture = await setup();
    service.searchRates.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({ currency: 'USD' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Não foi possível carregar');
  });
});
