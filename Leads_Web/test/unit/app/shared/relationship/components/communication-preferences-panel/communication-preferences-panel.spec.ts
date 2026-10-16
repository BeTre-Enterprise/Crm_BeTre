import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import type {
  Capability,
  CommunicationDecisionDto,
  CommunicationPreferenceDto,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { authStub } from '@testing/auth-stub';

import { RelationshipService } from '@shared/relationship/services/relationship.service';
import { CommunicationPreferencesPanel } from '@shared/relationship/components/communication-preferences-panel/communication-preferences-panel';

function aPreference(
  overrides: Partial<CommunicationPreferenceDto> = {},
): CommunicationPreferenceDto {
  return {
    id: 'p1',
    contactId: 'contact-1',
    channel: 'Email',
    purpose: null,
    state: 'OptOut',
    legalBasis: 'Pedido no rodapé do e-mail',
    evidence: 'Ticket 4412',
    recordedAt: '2026-06-01T10:00:00Z',
    changedAt: '2026-06-01T10:00:00Z',
    ...overrides,
  };
}

function allowAll(): CommunicationDecisionDto[] {
  return (['Email', 'WhatsApp'] as const).flatMap((channel) =>
    (['CommercialRelationship', 'Transactional'] as const).map((purpose) => ({
      contactId: 'contact-1',
      channel,
      purpose,
      allowed: true,
      reason: 'None' as const,
    })),
  );
}

describe('CommunicationPreferencesPanel', () => {
  let fixture: ComponentFixture<CommunicationPreferencesPanel>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  async function setup(
    options: {
      capabilities?: Capability[];
      preferences?: CommunicationPreferenceDto[];
      decisions?: CommunicationDecisionDto[];
    } = {},
  ): Promise<void> {
    const decisions = options.decisions ?? allowAll();
    let call = 0;

    service = {
      preferences: vi.fn().mockReturnValue(of(options.preferences ?? [])),

      canSend: vi.fn().mockImplementation(() => of(decisions[call++ % decisions.length])),
      recordPreference: vi.fn().mockReturnValue(of(aPreference())),
      preferenceHistory: vi.fn().mockReturnValue(
        of([
          {
            id: 'h1',
            channel: 'Email',
            purpose: null,
            state: 'OptOut',
            previousState: 'OptIn',
            occurredAt: '2026-06-01T10:00:00Z',
            source: 'crm',
            legalBasis: 'Pedido no rodapé do e-mail',
            evidence: 'Ticket 4412',
            changedByUserId: 'u1',
          },
        ]),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [CommunicationPreferencesPanel],
      providers: [
        { provide: RelationshipService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: options.capabilities ?? ['contacts.read', 'contacts.write'],
          }),
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn(), info: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CommunicationPreferencesPanel);
    fixture.componentRef.setInput('contactId', 'contact-1');
    fixture.detectChanges();
  }

  afterEach(() => TestBed.resetTestingModule());

  function text(): string {
    return fixture.nativeElement.textContent ?? '';
  }

  function buttonsWith(label: string): HTMLButtonElement[] {
    return Array.from(fixture.nativeElement.querySelectorAll('button')).filter((button) =>
      (button as HTMLButtonElement).textContent?.includes(label),
    ) as HTMLButtonElement[];
  }

  it('trata silêncio como ausência de pergunta, e não como permissão', async () => {
    await setup({ preferences: [] });

    expect(text()).toContain('Sem resposta');
    expect(text()).toContain('Ninguém perguntou ainda. Não vale como autorização.');
  });

  it('mantém E-mail e WhatsApp independentes', async () => {
    await setup({
      preferences: [
        aPreference({ id: 'p1', channel: 'Email', purpose: null, state: 'OptOut' }),
        aPreference({ id: 'p2', channel: 'WhatsApp', purpose: null, state: 'OptIn' }),
      ],
    });

    const instance = fixture.componentInstance;
    const emailChannelRow = instance['rowsFor']('Email')[0];
    const whatsAppChannelRow = instance['rowsFor']('WhatsApp')[0];


    expect(emailChannelRow.state).toBe('OptOut');
    expect(whatsAppChannelRow.state).toBe('OptIn');
  });

  it('pergunta ao servidor se pode enviar, em vez de recalcular a regra', async () => {
    await setup();



    expect(service['canSend']).toHaveBeenCalledTimes(4);
  });

  it('mostra por que não sai, e não apenas que não sai', async () => {
    await setup({
      decisions: allowAll().map((decision) => ({
        ...decision,
        allowed: false,
        reason: 'NoConsent' as const,
      })),
    });

    expect(text()).toContain('Hoje não sai: ninguém pediu autorização ainda.');
  });

  it('deixa a saída sempre à mão, sem esconder atrás de revelação', async () => {
    await setup();


    expect(buttonsWith('Registrar saída')).toHaveLength(6);
  });

  it('só registra a saída depois de confirmar', async () => {
    await setup();

    buttonsWith('Registrar saída')[0].click();
    fixture.detectChanges();

    expect(service['recordPreference']).not.toHaveBeenCalled();

    fixture.componentInstance['confirmPending']();

    expect(service['recordPreference']).toHaveBeenCalledWith('contact-1', {
      channel: 'Email',
      purpose: null,
      state: 'OptOut',
      legalBasis: null,
      evidence: null,
      source: 'crm',
    });
  });

  it('recarrega estados e decisões depois de mudar a preferência', async () => {
    await setup();

    buttonsWith('Registrar saída')[0].click();
    fixture.componentInstance['confirmPending']();



    expect(service['preferences']).toHaveBeenCalledTimes(2);
    expect(service['canSend']).toHaveBeenCalledTimes(8);
  });

  it('não autoriza sem base legal', async () => {
    await setup();

    buttonsWith('Autorizar')[0].click();
    fixture.detectChanges();

    fixture.componentInstance['confirmAuthorize']();


    expect(service['recordPreference']).not.toHaveBeenCalled();

    fixture.componentInstance['consentForm'].controls.legalBasis.setValue('Formulário do site');
    fixture.componentInstance['confirmAuthorize']();

    expect(service['recordPreference']).toHaveBeenCalledWith(
      'contact-1',
      expect.objectContaining({ state: 'OptIn', legalBasis: 'Formulário do site' }),
    );
  });

  it('esconde as ações de quem não pode registrar preferência', async () => {
    await setup({ capabilities: ['contacts.read'] });

    expect(buttonsWith('Registrar saída')).toHaveLength(0);
    expect(buttonsWith('Autorizar')).toHaveLength(0);
    expect(text()).toContain('Alterar preferência não faz parte do seu acesso');
  });

  it('esconde base legal e evidência de quem não tem acesso a LGPD', async () => {
    await setup({
      capabilities: ['contacts.read', 'contacts.write'],
      preferences: [aPreference()],
    });



    expect(text()).toContain('Pediu para sair');
    expect(text()).not.toContain('Base legal:');
    expect(text()).not.toContain('Ticket 4412');
  });

  it('mostra base legal para quem tem acesso a LGPD', async () => {
    await setup({
      capabilities: ['contacts.read', 'contacts.write', 'lgpd.read'],
      preferences: [aPreference()],
    });

    expect(text()).toContain('Base legal: Pedido no rodapé do e-mail');
    expect(text()).toContain('Ticket 4412');
  });

  it('só busca o histórico quando alguém abre', async () => {
    await setup();

    expect(service['preferenceHistory']).not.toHaveBeenCalled();

    buttonsWith('Ver histórico de preferências')[0].click();
    fixture.detectChanges();

    expect(service['preferenceHistory']).toHaveBeenCalledWith('contact-1');
    expect(text()).toContain('Pediu para sair');
  });
});
