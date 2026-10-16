import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject, of } from 'rxjs';

import type { Capability, OpportunityOverview } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { OpportunityDetailPage } from '@features/opportunities/pages/opportunity-detail/opportunity-detail';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

function overview(partial: Partial<OpportunityOverview> = {}): OpportunityOverview {
  return {
    id: 'opp-1',
    title: 'Projeto BI',
    status: 'Open',
    stageId: 'stage-1',
    stageName: 'Discovery',
    expectedValue: 12000,
    probability: 0.6,
    weightedValue: 7200,
    expectedCloseDate: '2026-05-20T00:00:00Z',
    revenueRecurrence: 'OneTime',
    categoryName: 'Consultoria',
    sourceName: 'Indicação',
    createdAt: '2026-04-06T12:00:00Z',
    updatedAt: '2026-05-06T12:00:00Z',
    company: { id: 'company-1', name: 'Cliente SA', tradeName: 'Cliente', isArchived: false },
    owner: { id: 'owner-1', name: 'Maria Comercial', email: 'maria@betre.local' },
    primaryContact: {
      id: 'contact-1',
      name: 'Maria Cliente',
      title: 'Gerente de TI',
      isPrimary: true,
    },
    involvedContacts: [
      { id: 'contact-2', name: 'João Técnico', title: 'Arquiteto', isPrimary: false },
    ],
    metrics: {
      ageInDays: 30,
      daysInCurrentStage: 11,
      estimateCount: 1,
      proposalCount: 1,
      openActivityCount: 1,
      overdueActivityCount: 0,
      noteCount: 0,
      attachmentCount: 0,
      lastInteractionAt: '2026-05-06T12:00:00Z',
      nextActivityAt: null,
    },
    upcomingActivities: [
      { id: 'act-1', type: 'Call', subject: 'Ligar para Maria', status: 'Open', dueAt: null },
    ],
    estimates: [
      {
        id: 'est-1',
        opportunityId: 'opp-1',
        version: 1,
        status: 'Approved',
        finalPrice: 10000,
        currency: 'BRL',
        createdAt: '2026-04-20T12:00:00Z',
      },
    ],
    proposals: [
      {
        id: 'prop-1',
        opportunityId: 'opp-1',
        version: 2,
        status: 'Sent',
        finalPrice: 12000,
        currency: 'BRL',
        createdAt: '2026-05-01T12:00:00Z',
        sentAt: '2026-05-02T12:00:00Z',
      },
    ],
    stageHistory: [
      {
        id: 'hist-1',
        changedAt: '2026-05-01T10:00:00Z',
        fromStageName: 'Lead',
        toStageId: 'stage-1',
        toStageName: 'Discovery',
        changedByUserId: 'owner-1',
        daysInStage: 11,
      },
    ],
    leads: [],
    ...partial,
  } as OpportunityOverview;
}

describe('OpportunityDetailPage', () => {
  let fixture: ComponentFixture<OpportunityDetailPage>;
  let service: Record<string, ReturnType<typeof vi.fn>>;
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  async function setup(
    capabilities: readonly Capability[] = FULL_ACCESS,
    result: OpportunityOverview = overview(),
  ): Promise<void> {
    service = {
      overview: vi.fn().mockReturnValue(of(result)),
      moveStage: vi.fn().mockReturnValue(of({ id: 'opp-1' })),
      markWon: vi.fn().mockReturnValue(of({ id: 'opp-1' })),
      markLost: vi.fn().mockReturnValue(of({ id: 'opp-1' })),
      reopen: vi.fn().mockReturnValue(of({ id: 'opp-1' })),
      delete: vi.fn().mockReturnValue(of(void 0)),
      stages: vi
        .fn()
        .mockReturnValue(of([{ id: 'stage-2', name: 'Proposal', sortOrder: 2, isActive: true }])),
      timeline: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
      notes: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
      attachments: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
    };
    queryParams = new BehaviorSubject(convertToParamMap({}));

    await TestBed.configureTestingModule({
      imports: [OpportunityDetailPage],
      providers: [
        provideRouter([{ path: '**', children: [] }]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { paramMap: convertToParamMap({ id: 'opp-1' }) },
            queryParamMap: queryParams.asObservable(),
          },
        },
        { provide: AuthService, useValue: authStub({ capabilities, user: { id: 'admin-1' } }) },
        { provide: OpportunitiesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: UsersLookupService,
          useValue: { getOwnerOptions: () => of([{ id: 'owner-1', label: 'Maria Comercial' }]) },
        },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(OpportunityDetailPage);
    fixture.detectChanges();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }



  it('responde estado, forecast e próxima ação na primeira tela', async () => {
    await setup();

    expect(service['overview']).toHaveBeenCalledWith('opp-1');
    expect(text()).toContain('Projeto BI');
    expect(text()).toContain('Maria Comercial');
    expect(text()).toContain('Discovery');
    expect(text()).toContain('Há 11 dias nesta etapa');
    expect(text()).toContain('Nada agendado');
  });


  it('não busca histórico, estimativas e propostas em chamadas separadas', async () => {
    await setup();

    expect(service['getById']).toBeUndefined();
    expect(service['stageHistory']).toBeUndefined();
  });


  it('não inventa forecast quando o backend não calculou', async () => {
    await setup(FULL_ACCESS, overview({ weightedValue: null, probability: null }));

    expect(text()).toContain('Sem previsão');
  });

  it('mantém a aba na URL para o link abrir onde a conversa parou', async () => {
    await setup();

    (fixture.componentInstance as unknown as { switchTab(tab: string): void }).switchTab(
      'commercial',
    );

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({ queryParams: { tab: 'commercial' } }),
    );

    queryParams.next(convertToParamMap({ tab: 'commercial' }));
    fixture.detectChanges();

    expect(text()).toContain('v1 · Approved');
    expect(text()).toContain('v2 · Sent');
  });


  it('cria estimativa, proposta e atividade herdando o negócio', async () => {
    await setup();
    queryParams.next(convertToParamMap({ tab: 'commercial' }));
    fixture.detectChanges();

    const links = [...(fixture.nativeElement as HTMLElement).querySelectorAll('a')];
    const estimate = links.find((a) => a.textContent?.includes('Nova estimativa'));
    const proposal = links.find((a) => a.textContent?.includes('Nova proposta'));

    expect(estimate?.getAttribute('href')).toContain('/app/estimates/new');
    expect(estimate?.getAttribute('href')).toContain('opportunityId=opp-1');
    expect(proposal?.getAttribute('href')).toContain('opportunityId=opp-1');

    queryParams.next(convertToParamMap({ tab: 'activities' }));
    fixture.detectChanges();

    const activity = [...(fixture.nativeElement as HTMLElement).querySelectorAll('a')].find((a) =>
      a.textContent?.includes('Nova atividade'),
    );
    expect(activity?.getAttribute('href')).toContain('opportunityId=opp-1');
    expect(activity?.getAttribute('href')).toContain('companyId=company-1');
  });


  it('mostra o desfecho e o motivo estruturado quando o negócio está fechado', async () => {
    await setup(
      FULL_ACCESS,
      overview({
        status: 'Lost',
        lostAt: '2026-05-10T12:00:00Z',
        lossReasonName: 'Preço',
        lostReason: 'Concorrente entrou 20% abaixo',
      }),
    );

    expect(text()).toContain('Preço');
    expect(text()).toContain('Concorrente entrou 20% abaixo');
    expect(text()).toContain('Reabrir');
    expect(text()).not.toContain('Marcar ganha');
  });


  it('recarrega o negócio inteiro depois de mover etapa, ganhar e perder', async () => {
    await setup();
    const component = fixture.componentInstance as unknown as {
      moveStage(event: { stageId: string; reason: string | null }): void;
      markWon(value: number | null): void;
      markLost(decision: { lossReasonId: string; reason: string }): void;
    };

    component.moveStage({ stageId: 'stage-2', reason: 'Avançou tecnicamente' });
    expect(service['moveStage']).toHaveBeenCalledWith('opp-1', {
      stageId: 'stage-2',
      reason: 'Avançou tecnicamente',
    });

    component.markWon(15000);
    expect(service['markWon']).toHaveBeenCalledWith('opp-1', { wonValue: 15000 });

    component.markLost({ lossReasonId: 'reason-budget', reason: 'Sem budget' });
    expect(service['markLost']).toHaveBeenCalledWith('opp-1', {
      lossReasonId: 'reason-budget',
      reason: 'Sem budget',
    });


    expect(service['overview']).toHaveBeenCalledTimes(4);
  });

  it('sends no detail as null, not as empty text', () => {


    return setup().then(() => {
      (
        fixture.componentInstance as unknown as {
          markLost(decision: { lossReasonId: string; reason: string }): void;
        }
      ).markLost({ lossReasonId: 'reason-price', reason: '' });

      expect(service['markLost']).toHaveBeenCalledWith('opp-1', {
        lossReasonId: 'reason-price',
        reason: null,
      });
    });
  });


  it('esconde a exclusão atrás do menu secundário', async () => {
    await setup();

    expect(text()).not.toContain('Excluir oportunidade');

    (fixture.componentInstance as unknown as { toggleMoreActions(): void }).toggleMoreActions();
    fixture.detectChanges();

    expect(text()).toContain('Excluir oportunidade');
  });

  it('mostra o caminho do negócio com quem moveu e o tempo parado', async () => {
    await setup();
    queryParams.next(convertToParamMap({ tab: 'history' }));
    fixture.detectChanges();

    expect(text()).toContain('Maria Comercial');
    expect(text()).toContain('11 dias nesta etapa');
  });

  it('esconde ações de escrita para perfil de leitura', async () => {
    await setup([
      'opportunities.read',
      'estimates.read',
      'proposals.read',
      'activities.read',
    ] as Capability[]);

    expect(text()).not.toContain('Editar');
    expect(text()).not.toContain('Mover etapa');
    expect(text()).not.toContain('Marcar ganha');
  });
});
