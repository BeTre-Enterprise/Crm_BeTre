import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject, of } from 'rxjs';

import type { Capability, CompanyOverview } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { CompaniesService } from '@features/companies/services/companies.service';
import { CompanyDetailPage } from '@features/companies/pages/company-detail/company-detail';
import { QuickCreateService } from '@features/quick-create/quick-create.service';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

function overview(partial: Partial<CompanyOverview> = {}): CompanyOverview {
  return {
    id: 'company-1',
    name: 'Cliente SA',
    tradeName: 'Cliente',
    isArchived: false,
    createdAt: '2026-05-06T12:00:00Z',
    owner: { id: 'owner-1', name: 'Maria Comercial', email: 'maria@betre.local' },
    metrics: {
      contactCount: 1,
      openOpportunityCount: 1,
      openOpportunityValue: 4000,
      wonOpportunityCount: 2,
      wonOpportunityValue: 9000,
      lostOpportunityCount: 0,
      openActivityCount: 1,
      overdueActivityCount: 0,
      noteCount: 0,
      attachmentCount: 0,
      lastInteractionAt: '2026-05-06T12:00:00Z',
      nextActivityAt: null,
    },
    contacts: [
      {
        id: 'contact-1',
        name: 'Ana Decisora',
        title: 'Diretora',
        email: 'ana@cliente.com',
        isPrimary: true,
      },
    ],
    openOpportunities: [
      {
        id: 'opp-1',
        title: 'BI Financeiro',
        status: 'Open',
        stageId: 'stage-1',
        stageName: 'Negociação',
        expectedValue: 4000,
        probability: 0.5,
        createdAt: '2026-05-06T12:00:00Z',
      },
    ],
    closedOpportunities: [],
    upcomingActivities: [
      { id: 'act-1', type: 'Call', subject: 'Ligar para Ana', status: 'Open', dueAt: null },
    ],
    leads: [],
    recentEstimates: [],
    recentProposals: [],
    ...partial,
  } as CompanyOverview;
}

describe('CompanyDetailPage', () => {
  let fixture: ComponentFixture<CompanyDetailPage>;
  let service: Record<string, ReturnType<typeof vi.fn>>;
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  async function setup(
    capabilities: readonly Capability[] = FULL_ACCESS,
    result: CompanyOverview = overview(),
  ): Promise<void> {
    service = {
      overview: vi.fn().mockReturnValue(of(result)),
      duplicates: vi.fn().mockReturnValue(of({ candidates: [] })),
      archive: vi.fn().mockReturnValue(of({})),
      unarchive: vi.fn().mockReturnValue(of({})),
      timeline: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
      notes: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
      attachments: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
    };
    queryParams = new BehaviorSubject(convertToParamMap({}));

    await TestBed.configureTestingModule({
      imports: [CompanyDetailPage],
      providers: [
        provideRouter([{ path: '**', children: [] }]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { paramMap: convertToParamMap({ id: 'company-1' }) },
            queryParamMap: queryParams.asObservable(),
          },
        },
        { provide: AuthService, useValue: authStub({ capabilities }) },
        { provide: CompaniesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: UsersLookupService,
          useValue: { getOwnerOptions: () => of([{ id: 'owner-1', label: 'Maria Comercial' }]) },
        },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(CompanyDetailPage);
    fixture.detectChanges();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }



  it('responde conta, relacionamento e próxima ação na primeira tela', async () => {
    await setup();

    expect(service['overview']).toHaveBeenCalledWith('company-1');
    expect(text()).toContain('Cliente SA');
    expect(text()).toContain('Maria Comercial');
    expect(text()).toContain('Nada agendado');
    expect(text()).toContain('Última interação');
  });


  it('não busca contatos e oportunidades em chamadas separadas', async () => {
    await setup();

    expect(service['contacts']).toBeUndefined();
    expect(service['opportunities']).toBeUndefined();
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

    queryParams.next(convertToParamMap({ tab: 'contacts' }));
    fixture.detectChanges();

    expect(text()).toContain('Ana Decisora');
  });

  it('cria contato a partir do contexto da conta, sem sair da conta', async () => {


    await setup();
    queryParams.next(convertToParamMap({ tab: 'contacts' }));
    fixture.detectChanges();

    const button = [...fixture.nativeElement.querySelectorAll('button')].find(
      (element: HTMLButtonElement) => element.textContent?.includes('Novo contato'),
    ) as HTMLButtonElement;

    button.click();

    expect(TestBed.inject(QuickCreateService).current()).toEqual({
      kind: 'contact',
      context: { companyId: 'company-1', companyName: 'Cliente SA' },
    });
  });


  it('orienta o próximo passo quando a conta não tem pessoas', async () => {
    await setup(
      FULL_ACCESS,
      overview({ contacts: [], metrics: { ...overview().metrics, contactCount: 0 } }),
    );
    queryParams.next(convertToParamMap({ tab: 'contacts' }));
    fixture.detectChanges();

    expect(text()).toContain('Sem pessoas cadastradas');
    expect(text()).toContain('cadastre ao menos o interlocutor principal');
  });


  it('esconde a ação destrutiva atrás do menu secundário', async () => {
    await setup();

    expect(text()).not.toContain('Arquivar conta');

    (fixture.componentInstance as unknown as { toggleMoreActions(): void }).toggleMoreActions();
    fixture.detectChanges();

    expect(text()).toContain('Arquivar conta');
  });

  it('esconde ações de escrita para perfil de leitura', async () => {
    await setup(['companies.read', 'contacts.read', 'opportunities.read'] as Capability[]);
    queryParams.next(convertToParamMap({ tab: 'contacts' }));
    fixture.detectChanges();

    expect(text()).not.toContain('Novo contato');
    expect(text()).not.toContain('Editar');
  });
});
