import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of } from 'rxjs';

import type { LeadAdminListItem } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { LeadsService } from '@features/leads/services/leads.service';
import { LeadsListPage } from '@features/leads/pages/leads-list/leads-list';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

function lead(overrides: Partial<LeadAdminListItem> = {}): LeadAdminListItem {
  return {
    id: 'lead-1',
    name: 'Maria Cliente',
    email: 'maria@cliente.com',
    company: 'Cliente SA',
    service: 'BI',
    source: 'Site',
    status: 'Created',
    priority: 'Urgent',
    score: 78,
    createdAt: '2026-05-06T12:00:00Z',
    ownerUserId: 'owner-1',
    lastInteractionAt: null,
    nextActivityAt: null,
    ...overrides,
  };
}

describe('LeadsListPage', () => {
  let fixture: ComponentFixture<LeadsListPage>;
  let service: {
    search: ReturnType<typeof vi.fn>;
    assignOwner: ReturnType<typeof vi.fn>;
    setPriority: ReturnType<typeof vi.fn>;
  };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  async function setup(
    items: readonly LeadAdminListItem[] = [lead()],
    params: Record<string, string> = { status: 'Created', page: '1' },
  ): Promise<void> {
    service = {
      search: vi.fn().mockReturnValue(of({ page: 1, pageSize: 20, total: items.length, items })),
      assignOwner: vi.fn().mockReturnValue(of({})),
      setPriority: vi.fn().mockReturnValue(of({})),
    };
    queryParams = new BehaviorSubject(convertToParamMap(params));

    await TestBed.configureTestingModule({
      imports: [LeadsListPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: queryParams.asObservable(),
            snapshot: { queryParamMap: convertToParamMap({}) },
          },
        },
        { provide: AuthService, useValue: authStub({ capabilities: FULL_ACCESS }) },
        { provide: LeadsService, useValue: service },
        {
          provide: UsersLookupService,
          useValue: {
            getOwnerOptions: () =>
              of([{ id: 'owner-1', label: 'Maria Comercial (maria@betre.local)' }]),
          },
        },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(LeadsListPage);
    fixture.detectChanges();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  it('mostra o lead com os sinais que decidem a fila', async () => {
    await setup();

    expect(text()).toContain('Maria Cliente');
    expect(text()).toContain('Cliente SA');
    expect(text()).toContain('Novo');
    expect(text()).toContain('Urgente');
    expect(text()).toContain('78');
    expect(service.search).toHaveBeenCalledWith(expect.objectContaining({ status: 'Created' }));
  });



  it('abre ordenada por prioridade, não por data de entrada', async () => {
    await setup([lead()], { page: '1' });

    expect(service.search).toHaveBeenCalledWith(
      expect.objectContaining({ sortBy: 'priority', sortDir: 'desc' }),
    );
  });

  it('escreve o recorte na URL para que o link abra a mesma fila', async () => {
    await setup();



    const preset = [...fixture.nativeElement.querySelectorAll('[role="radio"]')].find(
      (button: HTMLElement) => button.textContent?.includes('Sem responsável'),
    ) as HTMLButtonElement;
    preset.click();

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({ queryParams: expect.objectContaining({ unassigned: true }) }),
    );
  });



  it('não manda responsável junto com o recorte de sem responsável', async () => {
    await setup([lead()], { unassigned: 'true', ownerId: 'owner-1' });

    expect(service.search).toHaveBeenCalledWith(
      expect.objectContaining({ unassigned: true, ownerId: null }),
    );
  });



  it('distingue o lead nunca trabalhado do lead parado', async () => {
    await setup([
      lead(),
      lead({ id: 'lead-2', name: 'Joao Antigo', lastInteractionAt: '2026-05-01T10:00:00Z' }),
    ]);

    expect(text()).toContain('Nunca trabalhado');
    expect(text()).toContain('Nada agendado');
  });


  const chooseInListbox = (ariaLabel: string, optionLabel: string): void => {
    const trigger = [...fixture.nativeElement.querySelectorAll('.listbox__trigger')].find(
      (element: HTMLButtonElement) => element.getAttribute('aria-label') === ariaLabel,
    ) as HTMLButtonElement;
    trigger.click();
    fixture.detectChanges();

    const option = [...fixture.nativeElement.querySelectorAll('[role="option"]')].find(
      (element: HTMLElement) => element.textContent?.trim().startsWith(optionLabel),
    ) as HTMLElement;
    option.click();
    fixture.detectChanges();
  };

  it('atribui responsável sem sair da fila', async () => {
    await setup();


    chooseInListbox('Responsável por Maria Cliente', 'Maria Comercial');

    expect(service.assignOwner).toHaveBeenCalledWith('lead-1', 'owner-1');
  });

  it('muda a prioridade sem abrir o lead', async () => {
    await setup();

    chooseInListbox('Prioridade de Maria Cliente', 'Baixa');

    expect(service.setPriority).toHaveBeenCalledWith('lead-1', 'Low');
  });

  it('reflete os filtros avançados na URL', async () => {
    await setup();

    fixture.componentInstance['filtersForm'].patchValue({ company: 'BeTre', minScore: '60' });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ company: 'BeTre', minScore: '60', page: 1 }),
      }),
    );
  });
});
