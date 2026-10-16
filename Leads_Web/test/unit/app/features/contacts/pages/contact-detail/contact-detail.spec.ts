import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject, of } from 'rxjs';

import type { Capability, ContactOverview } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { ContactsService } from '@features/contacts/services/contacts.service';
import { ContactDetailPage } from '@features/contacts/pages/contact-detail/contact-detail';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

function overview(partial: Partial<ContactOverview> = {}): ContactOverview {
  return {
    id: 'contact-1',
    name: 'Maria Cliente',
    title: 'Gerente de TI',
    email: 'maria@cliente.com',
    phone: '(11) 99999-0000',
    whatsApp: null,
    isPrimary: true,
    createdAt: '2026-05-06T12:00:00Z',
    updatedAt: null,
    notes: null,
    company: { id: 'company-1', name: 'Cliente SA', tradeName: 'Cliente', isArchived: false },
    owner: { id: 'owner-1', name: 'Maria Comercial', email: 'maria@betre.local' },
    metrics: {
      openOpportunityCount: 1,
      openOpportunityValue: 4000,
      wonOpportunityCount: 2,
      openActivityCount: 1,
      overdueActivityCount: 0,
      noteCount: 0,
      attachmentCount: 0,
      lastInteractionAt: null,
      nextActivityAt: null,
    },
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
      { id: 'act-1', type: 'Call', subject: 'Ligar para Maria', status: 'Open', dueAt: null },
    ],
    leads: [],
    ...partial,
  } as ContactOverview;
}

describe('ContactDetailPage', () => {
  let fixture: ComponentFixture<ContactDetailPage>;
  let service: Record<string, ReturnType<typeof vi.fn>>;
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  async function setup(
    capabilities: readonly Capability[] = FULL_ACCESS,
    result: ContactOverview = overview(),
  ): Promise<void> {
    service = {
      overview: vi.fn().mockReturnValue(of(result)),
      duplicates: vi.fn().mockReturnValue(of({ candidates: [] })),
      delete: vi.fn().mockReturnValue(of(void 0)),
      timeline: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
      notes: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
      attachments: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
    };
    queryParams = new BehaviorSubject(convertToParamMap({}));

    await TestBed.configureTestingModule({
      imports: [ContactDetailPage],
      providers: [
        provideRouter([{ path: '**', children: [] }]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { paramMap: convertToParamMap({ id: 'contact-1' }) },
            queryParamMap: queryParams.asObservable(),
          },
        },
        { provide: AuthService, useValue: authStub({ capabilities, user: { id: 'admin-1' } }) },
        { provide: ContactsService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(ContactDetailPage);
    fixture.detectChanges();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }



  it('responde quem é, onde trabalha, quem cuida e qual a próxima ação', async () => {
    await setup();

    expect(service['overview']).toHaveBeenCalledWith('contact-1');
    expect(text()).toContain('Maria Cliente');
    expect(text()).toContain('Gerente de TI');
    expect(text()).toContain('Cliente');
    expect(text()).toContain('Maria Comercial');
    expect(text()).toContain('Nunca contatado');
    expect(text()).toContain('Nada agendado');
  });


  it('não busca o contato, as oportunidades e as atividades em chamadas separadas', async () => {
    await setup();

    expect(service['getById']).toBeUndefined();
    expect(service['byCompany']).toBeUndefined();
  });



  it('mostra os canais com o valor à vista e o link para a ferramenta da pessoa', async () => {
    await setup();
    const element = fixture.nativeElement as HTMLElement;

    expect(text()).toContain('maria@cliente.com');
    expect(text()).toContain('(11) 99999-0000');
    expect(element.querySelector('a[href="mailto:maria@cliente.com"]')).not.toBeNull();
    expect(element.querySelector('a[href="tel:11999990000"]')).not.toBeNull();
    expect(element.querySelector('a[href="https://wa.me/11999990000"]')).not.toBeNull();
  });

  it('mantém a aba na URL para o link abrir onde a conversa parou', async () => {
    await setup();

    (fixture.componentInstance as unknown as { switchTab(tab: string): void }).switchTab(
      'opportunities',
    );

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({ queryParams: { tab: 'opportunities' } }),
    );

    queryParams.next(convertToParamMap({ tab: 'opportunities' }));
    fixture.detectChanges();

    expect(text()).toContain('BI Financeiro');
  });


  it('leva para a empresa e cria atividade preservando o contexto do contato', async () => {
    await setup();
    const links = [...(fixture.nativeElement as HTMLElement).querySelectorAll('a')];

    const company = links.find((a) => a.textContent?.includes('Abrir empresa'));
    expect(company?.getAttribute('href')).toContain('/app/companies/company-1');

    const activity = links.find((a) => a.textContent?.includes('Nova atividade'));
    expect(activity?.getAttribute('href')).toContain('contactId=contact-1');
    expect(activity?.getAttribute('href')).toContain('companyId=company-1');
  });


  it('mantém negócios fechados na ficha do contato', async () => {
    await setup(
      FULL_ACCESS,
      overview({
        openOpportunities: [],
        closedOpportunities: [
          {
            id: 'opp-9',
            title: 'Projeto antigo',
            status: 'Won',
            stageId: 'stage-9',
            stageName: 'Ganho',
            expectedValue: 12000,
            probability: 1,
            createdAt: '2025-01-06T12:00:00Z',
          },
        ],
      }),
    );
    queryParams.next(convertToParamMap({ tab: 'opportunities' }));
    fixture.detectChanges();

    expect(text()).toContain('Projeto antigo');
    expect(text()).toContain('Nenhum negócio em aberto com esta pessoa.');
  });


  it('avisa quando o contato não tem canal cadastrado', async () => {
    await setup(FULL_ACCESS, overview({ email: null, phone: null, whatsApp: null }));

    expect(text()).toContain('Sem canal cadastrado');
  });


  it('esconde a ação destrutiva atrás do menu secundário', async () => {
    await setup();

    expect(text()).not.toContain('Excluir contato');

    (fixture.componentInstance as unknown as { toggleMoreActions(): void }).toggleMoreActions();
    fixture.detectChanges();

    expect(text()).toContain('Excluir contato');
  });

  it('exclui o contato e volta para a lista', async () => {
    await setup();

    (fixture.componentInstance as unknown as { deleteContact(): void }).deleteContact();

    expect(service['delete']).toHaveBeenCalledWith('contact-1');
    expect(router.navigate).toHaveBeenCalledWith(['/app/contacts']);
  });

  it('esconde ações de escrita para perfil de leitura', async () => {
    await setup(['contacts.read', 'opportunities.read', 'activities.read'] as Capability[]);

    expect(text()).not.toContain('Editar');
    expect(text()).not.toContain('Nova atividade');
  });
});
