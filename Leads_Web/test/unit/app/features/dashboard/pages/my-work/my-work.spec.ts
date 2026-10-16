import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import type { CrmMyWorkDto, WorkQueueResponse } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';

import { DashboardService } from '@features/dashboard/services/dashboard.service';
import { MyWorkPage } from '@features/dashboard/pages/my-work/my-work';
import { authStub } from '@testing/auth-stub';

describe('MyWorkPage', () => {
  let fixture: ComponentFixture<MyWorkPage>;
  let service: {
    getMyWork: ReturnType<typeof vi.fn>;
    getWorkQueue: ReturnType<typeof vi.fn>;
  };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  const queue: WorkQueueResponse = {
    ownerId: 'owner-1',
    generatedAtUtc: '2026-05-06T12:00:00Z',
    page: 1,
    pageSize: 25,
    total: 2,
    isTruncated: false,
    countsByType: [
      { type: 'OverdueActivity', count: 1 },
      { type: 'ExpiredProposal', count: 1 },
    ],
    items: [
      {
        id: 'proposal:p1',
        type: 'ExpiredProposal',
        severity: 'Critical',
        rank: 3004,
        reason: 'Enviada e a validade venceu há 4 dias, sem resposta.',
        title: 'Proposta v2 — App mobile',
        entityKind: 'Proposal',
        entityId: 'p1',
        actionUrl: '/app/proposals/p1',
        companyName: 'Bosch',
        opportunityTitle: 'App mobile',
        overdueDays: 4,
      },
      {
        id: 'activity:a1',
        type: 'OverdueActivity',
        severity: 'High',
        rank: 2002,
        reason: 'Atrasada há 2 dias.',
        title: 'Retomar proposta',
        entityKind: 'Activity',
        entityId: 'a1',
        actionUrl: '/app/activities/a1',
        companyName: 'Bosch',
        overdueDays: 2,
      },
    ],
  };

  const work: CrmMyWorkDto = {
    ownerId: 'owner-1',
    generatedAtUtc: '2026-05-06T12:00:00Z',
    assignedLeads: { total: 6, pendingActive: 2 },
    assignedOpportunities: { open: 3, openValue: 18000 },
    myActivities: { open: 5, overdue: 1, today: 2, upcoming: 3 },
    myEstimates: { drafts: 2 },
    myProposals: { drafts: 1, sentAwaitingReturn: 2 },
    attention: [
      { label: 'Atividades atrasadas', count: 1, severity: 'danger', type: 'overdueActivities' },
    ],
  };

  beforeEach(async () => {
    service = {
      getMyWork: vi.fn().mockReturnValue(of(work)),
      getWorkQueue: vi.fn().mockReturnValue(of(queue)),
    };
    queryParams = new BehaviorSubject(convertToParamMap({}));

    await TestBed.configureTestingModule({
      imports: [MyWorkPage],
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
          useValue: authStub({ capabilities: ['crm.read'] }),
        },
        { provide: DashboardService, useValue: service },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(MyWorkPage);
    fixture.detectChanges();
  });

  it('should render complete my-work metrics and the work queue', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Prioridades reais do pipeline');
    expect(text).toContain('Leads atribuídos');
    expect(text).toContain('6');
    expect(text).toContain('Atalhos rápidos');
    expect(
      (fixture.nativeElement as HTMLElement).querySelector('a[href^="/app/activities"]'),
    ).not.toBeNull();
  });

  it('should put the queue above the KPI cards', () => {

    const compiled = fixture.nativeElement as HTMLElement;
    const blocks = Array.from(
      compiled.querySelectorAll('.my-work-page__queue, .my-work-page__primary-kpis'),
    );

    expect(blocks[0]?.classList.contains('my-work-page__queue')).toBe(true);
  });

  it('should explain why each item is in the queue and where to act', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';


    expect(text).toContain('Enviada e a validade venceu há 4 dias, sem resposta.');
    expect(text).toContain('Atrasado há 4 dias');


    expect(text).toContain('Retomar');


    const target = (fixture.nativeElement as HTMLElement).querySelector(
      'a[href="/app/proposals/p1"]',
    );
    expect(target).not.toBeNull();
  });

  it('should keep the order the server sent', () => {


    const titles = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.work-queue__title'),
    ).map((node) => node.textContent?.trim());

    expect(titles).toEqual(['Proposta v2 — App mobile', 'Retomar proposta']);
  });

  it('should show severity as text and not only as colour', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Crítico');
    expect(text).toContain('Alto');
  });

  it('should offer a compact next-step state when the queue is clear', () => {
    service.getWorkQueue.mockReturnValueOnce(
      of({ ...queue, total: 0, items: [], countsByType: [] }),
    );
    queryParams.next(convertToParamMap({}));
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Nada pendente por aqui.');
    expect(text).toContain('Agendar um follow-up');
  });

  it('should filter the queue by type without hiding the other counts', () => {
    const page = fixture.componentInstance as unknown as {
      toggleQueueType(type: string): void;
      isQueueTypeActive(type: string): boolean;
    };

    page.toggleQueueType('OverdueActivity');

    expect(page.isQueueTypeActive('OverdueActivity')).toBe(true);
    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ queueType: 'OverdueActivity' }),
      }),
    );
  });

  it('should not ask for another owner queue without the capability', () => {


    const filters = service.getWorkQueue.mock.calls.at(-1)?.[0] as Record<string, unknown>;

    expect(filters['ownerId']).toBeNull();
    expect(filters['timeZone']).toBeTruthy();
  });

  it('should keep showing the queue when the KPI call fails', () => {


    service.getMyWork.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({}));
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Não foi possível carregar sua operação agora.');
    expect(text).toContain('Proposta v2 — App mobile');
  });

  it('should show empty state when user has no work', () => {
    service.getMyWork.mockReturnValueOnce(of({ ownerId: 'owner-1' }));
    queryParams.next(convertToParamMap({}));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Sem pendências');
  });

  it('should show error state when API fails', () => {
    service.getMyWork.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({}));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Não foi possível carregar sua operação agora.',
    );
  });

  it('should hide owner filter for non-admin and omit owner query param', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('#my-work-owner')).toBeNull();

    fixture.componentInstance['filtersForm'].setValue({
      from: '2026-05-01',
      to: '2026-05-31',
      ownerId: 'owner-1',
      queueType: '',
      queueSeverity: '',
    });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith([], {
      relativeTo: TestBed.inject(ActivatedRoute),
      queryParams: {
        from: '2026-05-01',
        to: '2026-05-31',
        ownerId: null,
        queueType: null,
        queueSeverity: null,
      },
    });
  });

  it('should link pending leads using the backend Created status', () => {
    const pending = (
      fixture.componentInstance as unknown as {
        followUpKpis(): readonly {
          label: string;
          route: string;
          queryParams: Record<string, unknown>;
        }[];
      }
    )
      .followUpKpis()
      .find((item) => item.label === 'Leads pendentes');

    expect(pending?.route).toBe('/app/leads');
    expect(pending?.queryParams).toEqual({ ownerId: 'owner-1', status: 'Created' });
  });
});
