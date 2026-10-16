import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { ToastService } from '@core/services/toast.service';
import { ContactsService } from '@features/contacts/services/contacts.service';

import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { OpportunityStakeholdersEditor } from '@features/opportunities/components/opportunity-stakeholders-editor/opportunity-stakeholders-editor';

describe('OpportunityStakeholdersEditor', () => {
  let fixture: ComponentFixture<OpportunityStakeholdersEditor>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  async function setup(overrides: Record<string, unknown> = {}): Promise<void> {
    service = {
      stakeholders: vi.fn().mockReturnValue(
        of([
          {
            id: 'stake-1',
            contactId: 'contact-1',
            contactName: 'Ana Decisora',
            contactTitle: 'Diretora',
            role: 'DecisionMaker',
            isPrimary: true,
          },
          {
            id: 'stake-2',
            contactId: 'contact-2',
            contactName: 'João Técnico',
            role: 'Technical',
            isPrimary: false,
          },
        ]),
      ),
      addStakeholder: vi.fn().mockReturnValue(of({ id: 'stake-3' })),
      updateStakeholder: vi.fn().mockReturnValue(of({ id: 'stake-2', isPrimary: true })),
      removeStakeholder: vi.fn().mockReturnValue(of(void 0)),
      ...overrides,
    };

    await TestBed.configureTestingModule({
      imports: [OpportunityStakeholdersEditor],
      providers: [
        provideRouter([]),
        { provide: OpportunitiesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: ContactsService,
          useValue: { byCompany: () => of({ items: [] }), search: () => of({ items: [] }) },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(OpportunityStakeholdersEditor);
    fixture.componentRef.setInput('opportunityId', 'opp-1');
    fixture.componentRef.setInput('companyId', 'company-1');
    fixture.componentRef.setInput('editable', true);
    fixture.detectChanges();
    await Promise.resolve();
    fixture.detectChanges();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  function component<T>(): T {
    return fixture.componentInstance as unknown as T;
  }

  afterEach(() => TestBed.resetTestingModule());

  it('lista os envolvidos com o papel de cada um e marca o principal', async () => {
    await setup();

    expect(text()).toContain('Ana Decisora');
    expect(text()).toContain('Quem assina');
    expect(text()).toContain('João Técnico');
    expect(text()).toContain('Avaliação técnica');
    expect(text()).toContain('Interlocutor principal');
  });

  it('adiciona uma pessoa com papel e observação', async () => {
    await setup();
    const instance = component<{
      startAdd(): void;
      form: { patchValue(value: Record<string, unknown>): void };
      add(): void;
    }>();

    instance.startAdd();
    instance.form.patchValue({ contactId: 'contact-3', role: 'Procurement', notes: 'Trava aqui' });
    instance.add();

    expect(service['addStakeholder']).toHaveBeenCalledWith('opp-1', {
      contactId: 'contact-3',
      role: 'Procurement',
      isPrimary: false,
      notes: 'Trava aqui',
    });
  });

  it('não chama a API sem escolher a pessoa', async () => {
    await setup();
    const instance = component<{ startAdd(): void; add(): void; formError(): string }>();

    instance.startAdd();
    instance.add();

    expect(service['addStakeholder']).not.toHaveBeenCalled();
    expect(instance.formError()).toContain('Escolha a pessoa');
  });


  it('promove alguém a interlocutor principal em uma chamada', async () => {
    await setup();

    component<{ makePrimary(stakeholder: Record<string, unknown>): void }>().makePrimary({
      id: 'stake-2',
      contactId: 'contact-2',
      role: 'Technical',
      isPrimary: false,
      notes: null,
    });

    expect(service['updateStakeholder']).toHaveBeenCalledWith(
      'opp-1',
      'stake-2',
      expect.objectContaining({ isPrimary: true }),
    );
    expect(service['stakeholders']).toHaveBeenCalledTimes(2);
  });

  it('explica a recusa quando a pessoa não é da empresa do negócio', async () => {
    await setup({ addStakeholder: vi.fn().mockReturnValue(throwError(() => new Error('400'))) });
    const instance = component<{
      startAdd(): void;
      form: { patchValue(value: Record<string, unknown>): void };
      add(): void;
      formError(): string;
    }>();

    instance.startAdd();
    instance.form.patchValue({ contactId: 'contact-de-fora' });
    instance.add();

    expect(instance.formError()).toContain('precisa ser da empresa do negócio');
  });

  it('remove um envolvido e recarrega a lista', async () => {
    await setup();

    component<{ remove(stakeholder: { id: string }): void }>().remove({ id: 'stake-2' });

    expect(service['removeStakeholder']).toHaveBeenCalledWith('opp-1', 'stake-2');
    expect(service['stakeholders']).toHaveBeenCalledTimes(2);
  });
});
