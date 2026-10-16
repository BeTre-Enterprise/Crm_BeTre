import type { Capability } from '@core/api/generated';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService } from '@core/users/users-lookup.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';

import { ProposalsService } from '@features/proposals/services/proposals.service';
import { ProposalsListPage } from '@features/proposals/pages/proposals-list/proposals-list';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('ProposalsListPage', () => {
  let fixture: ComponentFixture<ProposalsListPage>;
  let proposals: { search: ReturnType<typeof vi.fn> };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  async function setup(capabilities: readonly Capability[] = FULL_ACCESS): Promise<void> {
    proposals = {
      search: vi.fn().mockReturnValue(
        of({
          page: 1,
          pageSize: 20,
          total: 1,
          items: [
            {
              id: 'proposal-1',
              opportunityId: 'opp-1',
              version: 2,
              status: 'Sent',
              currency: 'BRL',
              finalPrice: 15000,
              validUntil: '2026-06-01T00:00:00Z',
              sentAt: '2026-05-10T12:00:00Z',
            },
          ],
        }),
      ),
    };
    queryParams = new BehaviorSubject(convertToParamMap({ status: 'Sent' }));

    await TestBed.configureTestingModule({
      imports: [ProposalsListPage],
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
        { provide: ProposalsService, useValue: proposals },
        {
          provide: OpportunitiesService,
          useValue: {
            search: () =>
              of({
                items: [
                  {
                    id: 'opp-1',
                    title: 'Projeto BI',
                    companyName: 'BeTre',
                    ownerUserId: 'owner-1',
                  },
                ],
              }),
          },
        },
        {
          provide: UsersLookupService,
          useValue: {
            getOwnerOptions: () =>
              of([
                { id: 'owner-1', label: 'Matheus Souza', email: 'matheus@betre.test', roles: [] },
              ]),
          },
        },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(ProposalsListPage);
    fixture.detectChanges();
  }

  afterEach(() => TestBed.resetTestingModule());

  it('should render proposals with status and pricing', async () => {
    await setup();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Projeto BI');
    expect(text).toContain('v2');
    expect(text).toContain('Enviada');
    expect(text).toContain('R$');
    expect(proposals.search).toHaveBeenCalledWith(expect.objectContaining({ status: 'Sent' }));
  });

  it('should reflect filters in query params', async () => {
    await setup();
    fixture.componentInstance['filters'].patchValue({ opportunityId: 'opp-1', status: 'Accepted' });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({
          opportunityId: 'opp-1',
          status: 'Accepted',
          page: 1,
        }),
      }),
    );
  });

  it('should hide write actions for Leitura role', async () => {
    await setup(['proposals.read']);

    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Nova proposta');
  });

  it('should show API errors consistently', async () => {
    await setup();
    proposals.search.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({}));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Não foi possível carregar propostas.',
    );
  });
});
