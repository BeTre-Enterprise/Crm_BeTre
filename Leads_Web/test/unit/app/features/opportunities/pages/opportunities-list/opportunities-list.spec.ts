import type { Capability } from '@core/api/generated';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService } from '@core/users/users-lookup.service';
import { CompaniesService } from '@features/companies/services/companies.service';

import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { OpportunitiesListPage } from '@features/opportunities/pages/opportunities-list/opportunities-list';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('OpportunitiesListPage', () => {
  let fixture: ComponentFixture<OpportunitiesListPage>;
  let service: { search: ReturnType<typeof vi.fn>; stages: ReturnType<typeof vi.fn> };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  async function setup(capabilities: readonly Capability[] = FULL_ACCESS): Promise<void> {
    service = {
      search: vi.fn().mockReturnValue(
        of({
          page: 1,
          pageSize: 20,
          total: 1,
          items: [
            {
              id: 'opp-1',
              title: 'Projeto BI',
              companyId: 'company-1',
              companyName: 'Cliente SA',
              ownerUserId: 'owner-1',
              stageId: 'stage-1',
              stageName: 'Proposal',
              status: 'Open',
              expectedValue: 12000,
              probability: 0.6,
              expectedCloseDate: '2026-05-20T00:00:00Z',
              updatedAt: '2026-05-06T12:00:00Z',
            },
          ],
        }),
      ),
      stages: vi
        .fn()
        .mockReturnValue(of([{ id: 'stage-1', name: 'Proposal', sortOrder: 1, isActive: true }])),
    };
    queryParams = new BehaviorSubject(convertToParamMap({ status: 'Open', stageId: 'stage-1' }));

    await TestBed.configureTestingModule({
      imports: [OpportunitiesListPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: queryParams.asObservable(),
            snapshot: { queryParamMap: convertToParamMap({}) },
          },
        },
        {
          provide: AuthService,
          useValue: authStub({ capabilities }),
        },
        { provide: OpportunitiesService, useValue: service },
        {
          provide: UsersLookupService,
          useValue: { getOwnerOptions: () => of([{ id: 'owner-1', label: 'Maria Comercial' }]) },
        },
        {
          provide: CompaniesService,
          useValue: { search: () => of({ items: [{ id: 'company-1', name: 'Cliente SA' }] }) },
        },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(OpportunitiesListPage);
    fixture.detectChanges();
  }

  afterEach(() => TestBed.resetTestingModule());

  it('should render opportunities with filters, badges and owner labels', async () => {
    await setup();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Projeto BI');
    expect(text).toContain('Cliente SA');
    expect(text).toContain('Maria Comercial');
    expect(text).toContain('Aberta');
    expect(service.search).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Open', stageId: 'stage-1' }),
    );
  });

  it('should reflect filters in query params', async () => {
    await setup();
    fixture.componentInstance['filtersForm'].patchValue({
      query: 'BI',
      status: 'Won',
      ownerId: 'owner-1',
    });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({
          query: 'BI',
          status: 'Won',
          ownerId: 'owner-1',
          page: 1,
        }),
      }),
    );
  });

  it('should hide write actions for Leitura role', async () => {
    await setup(['opportunities.read']);

    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Nova oportunidade');
  });

  it('should show API error consistently', async () => {
    await setup();
    service.search.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({}));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Não foi possível carregar as oportunidades.',
    );
  });
});
