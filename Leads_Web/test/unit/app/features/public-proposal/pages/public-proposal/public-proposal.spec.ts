import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';

import { PublicProposalPage } from '@features/public-proposal/pages/public-proposal/public-proposal';
import { PublicProposalService } from '@features/public-proposal/services/public-proposal.service';

describe('PublicProposalPage', () => {
  let fixture: ComponentFixture<PublicProposalPage>;
  let service: {
    view: ReturnType<typeof vi.fn>;
    accept: ReturnType<typeof vi.fn>;
    reject: ReturnType<typeof vi.fn>;
  };

  const proposal = {
    companyName: 'Cliente Exemplo Ltda',
    version: 2,
    status: 'Sent',
    validUntil: '2026-06-30T00:00:00Z',
    isExpired: false,
    canDecide: true,
    currency: 'BRL',
    finalPrice: 3900,
    showItemUnitPrices: true,
    showItemTotals: true,
    notes: null,
    items: [
      { title: 'Setup', nature: 'OneTime', quantity: 1, unitPrice: 3000, total: 3000 },
      {
        title: 'Sustentação',
        nature: 'Recurring',
        quantity: 1,
        unitPrice: 900,
        total: 900,
        recurrenceFrequency: 'Monthly',
        recurrenceInterval: 1,
        isIndefinite: true,
      },
      {
        title: 'Piloto',
        nature: 'NonFinancial',
        quantity: 0,
        unitPrice: 0,
        total: 0,
        consideration: 'Case',
      },
    ],
    sections: [],
  };

  const page = () =>
    fixture.componentInstance as unknown as {
      state(): string;
      name: { set(value: string): void };
      email: { set(value: string): void };
      comment: { set(value: string): void };
      formError(): string;
      startAccept(): void;
      startReject(): void;
      closedReason(): string;
    };

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

  async function setup(
    overrides: Partial<typeof proposal> | null = {},
    token = 'tok-123',
  ): Promise<void> {
    service = {
      view: vi
        .fn()
        .mockReturnValue(
          overrides === null
            ? throwError(() => ({ status: 404 }))
            : of({ ...proposal, ...overrides }),
        ),
      accept: vi
        .fn()
        .mockReturnValue(
          of({ decision: 'Accepted', decidedAt: '2026-05-20T10:00:00Z', message: 'Obrigado!' }),
        ),
      reject: vi
        .fn()
        .mockReturnValue(
          of({ decision: 'Rejected', decidedAt: '2026-05-20T10:00:00Z', message: 'Recebemos.' }),
        ),
    };

    TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [PublicProposalPage],
      providers: [
        { provide: PublicProposalService, useValue: service },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ token }) } },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PublicProposalPage);
    fixture.detectChanges();
  }

  it('mostra o documento sem nenhum caminho para dentro do CRM', async () => {
    await setup();

    expect(service.view).toHaveBeenCalledWith('tok-123');
    expect(text()).toContain('Cliente Exemplo Ltda');
    expect(text()).toContain('v2');



    expect((fixture.nativeElement as HTMLElement).querySelectorAll('a').length).toBe(0);
  });

  it('apresenta cada natureza como o cliente a lê', async () => {
    await setup();

    expect(text()).toContain('Mensal, por prazo indeterminado');
    expect(text()).toContain('Sem cobrança');
    expect(text()).toContain('Contrapartida: case de sucesso');
    expect(text()).toContain('não entram no total');
  });

  it('trata todo link fechado com a mesma resposta', async () => {


    await setup(null);

    expect(page().state()).toBe('unavailable');
    expect(text()).toContain('Este link não está disponível');
    expect(text()).not.toContain('revogado');
    expect(text()).not.toContain('expirou');
  });

  it('não oferece decisão quando a API já disse que não cabe', async () => {


    await setup({ canDecide: false, isExpired: true });

    expect(text()).toContain('A validade desta proposta venceu');
    expect(text()).not.toContain('Aceitar proposta');
  });

  it('diz que a proposta foi retirada por quem a enviou', async () => {
    await setup({ canDecide: false, status: 'Cancelled', isExpired: false });

    expect(page().closedReason()).toContain('retirada');
  });

  it('diz que a proposta já foi aceita, sem oferecer nova decisão', async () => {
    await setup({ canDecide: false, status: 'Accepted', isExpired: false });

    expect(page().closedReason()).toContain('já foi aceita');
    expect(text()).not.toContain('Aceitar proposta');
  });

  it('exige identificação antes de registrar a decisão', async () => {
    await setup();

    page().startAccept();

    expect(service.accept).not.toHaveBeenCalled();
    expect(page().formError()).toContain('nome e e-mail');
  });

  it('exige motivo para recusar, e não para aceitar', async () => {
    await setup();
    page().name.set('Fulano');
    page().email.set('fulano@cliente.com');

    page().startReject();
    expect(service.reject).not.toHaveBeenCalled();
    expect(page().formError()).toContain('motivo');

    page().startAccept();
    expect(service.accept).toHaveBeenCalledWith('tok-123', {
      name: 'Fulano',
      email: 'fulano@cliente.com',
      comment: null,
    });
  });

  it('mostra o estado final e não repete o comando', async () => {
    await setup();
    page().name.set('Fulano');
    page().email.set('fulano@cliente.com');

    page().startAccept();
    fixture.detectChanges();

    expect(page().state()).toBe('decided');
    expect(text()).toContain('Proposta aceita');



    expect(text()).not.toContain('Aceitar proposta');

    page().startAccept();
    expect(service.accept).toHaveBeenCalledTimes(1);
  });

  it('explica a recusa da API sem expor o que ela esconde', async () => {
    await setup();
    service.accept.mockReturnValue(throwError(() => ({ status: 404 })));
    page().name.set('Fulano');
    page().email.set('fulano@cliente.com');

    page().startAccept();

    expect(page().formError()).toBe('Este link não está mais disponível.');
    expect(page().state()).toBe('proposal');
  });

  it('avisa sobre excesso de tentativas em vez de falhar em silêncio', async () => {
    await setup();
    service.accept.mockReturnValue(throwError(() => ({ status: 429 })));
    page().name.set('Fulano');
    page().email.set('fulano@cliente.com');

    page().startAccept();

    expect(page().formError()).toContain('Muitas tentativas');
  });

  it('não chama a API quando não há token', async () => {
    await setup({}, '');

    expect(service.view).not.toHaveBeenCalled();
    expect(page().state()).toBe('unavailable');
  });
});
