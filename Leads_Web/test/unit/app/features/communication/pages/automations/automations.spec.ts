import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import type {
  AutomationRuleDto,
  Capability,
  CommunicationDeliveryDto,
  CommunicationTemplateDto,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { authStub } from '@testing/auth-stub';

import { CommunicationAdminService } from '@features/communication/services/communication-admin.service';
import { CommunicationAutomationsPage } from '@features/communication/pages/automations/automations';

function aTemplate(overrides: Partial<CommunicationTemplateDto> = {}): CommunicationTemplateDto {
  return {
    id: 't1',
    code: 'aniversario',
    name: 'Aniversário',
    category: 'PersonBirthday',
    channel: 'Email',
    purpose: 'CommercialRelationship',
    isActive: true,
    currentRevisionNumber: 1,
    createdAt: '2026-05-01T10:00:00Z',
    ...overrides,
  };
}

function aRule(overrides: Partial<AutomationRuleDto> = {}): AutomationRuleDto {
  return {
    id: 'r1',
    name: 'Aniversário da pessoa',
    type: 'PersonBirthday',
    templateId: 't1',
    templateName: 'Aniversário',
    templateCode: 'aniversario',
    templateIsActive: true,
    channel: 'Email',
    purpose: 'CommercialRelationship',
    isActive: false,
    sendHourLocal: 9,
    createdAt: '2026-05-01T10:00:00Z',
    ...overrides,
  };
}

function aDelivery(overrides: Partial<CommunicationDeliveryDto> = {}): CommunicationDeliveryDto {
  return {
    id: 'd1',
    ruleId: 'r1',
    ruleName: 'Aniversário da pessoa',
    templateId: 't1',
    templateRevisionNumber: 1,
    contactId: 'c1',
    channel: 'Email',
    purpose: 'CommercialRelationship',
    status: 'Sent',
    skipReason: 'None',
    failureKind: 'None',
    attempts: 1,
    scheduledFor: '2026-05-12',
    occurrenceYear: 2026,
    createdAt: '2026-05-12T12:00:00Z',
    canRetry: false,
    ...overrides,
  };
}

describe('CommunicationAutomationsPage', () => {
  let fixture: ComponentFixture<CommunicationAutomationsPage>;
  let service: Record<string, ReturnType<typeof vi.fn>>;
  let toasts: Record<string, ReturnType<typeof vi.fn>>;

  async function setup(
    options: {
      capabilities?: Capability[];
      rules?: AutomationRuleDto[];
      templates?: CommunicationTemplateDto[];
      deliveries?: CommunicationDeliveryDto[];
      activateFails?: string;
    } = {},
  ): Promise<void> {
    service = {
      listRules: vi.fn().mockReturnValue(of(options.rules ?? [aRule()])),
      listTemplates: vi.fn().mockReturnValue(of(options.templates ?? [aTemplate()])),
      deliveries: vi.fn().mockReturnValue(of(options.deliveries ?? [aDelivery()])),
      createRule: vi.fn().mockReturnValue(of(aRule())),
      activateRule: vi
        .fn()
        .mockImplementation(() =>
          options.activateFails
            ? throwError(() => ({ error: { message: options.activateFails } }))
            : of(aRule({ isActive: true })),
        ),
      deactivateRule: vi.fn().mockReturnValue(of(aRule({ isActive: false }))),
      retry: vi.fn().mockReturnValue(of(aDelivery({ status: 'Sent' }))),
    };

    toasts = { success: vi.fn(), error: vi.fn(), info: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [CommunicationAutomationsPage],
      providers: [
        provideRouter([]),
        { provide: CommunicationAdminService, useValue: service },
        { provide: ToastService, useValue: toasts },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: options.capabilities ?? [
              'communication-automations.read',
              'communication-automations.write',
              'communication-templates.read',
            ],
          }),
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CommunicationAutomationsPage);
    fixture.detectChanges();
  }

  afterEach(() => TestBed.resetTestingModule());

  function text(): string {
    return fixture.nativeElement.textContent ?? '';
  }

  function buttonWith(label: string): HTMLButtonElement | undefined {
    return Array.from(fixture.nativeElement.querySelectorAll('button')).find((button) =>
      (button as HTMLButtonElement).textContent?.includes(label),
    ) as HTMLButtonElement | undefined;
  }

  it('diz que a preferência do contato prevalece', async () => {
    await setup();


    expect(text()).toContain('preferências do contato sempre prevalecem');
  });

  it('não oferece disparo manual', async () => {
    await setup();


    expect(buttonWith('Enviar agora')).toBeUndefined();
    expect(buttonWith('Disparar')).toBeUndefined();
  });

  it('só oferece template ativo na criação da regra', async () => {
    await setup({
      templates: [aTemplate({ id: 't1' }), aTemplate({ id: 't2', isActive: false })],
    });



    expect(fixture.componentInstance['templateOptions']().map((o) => o.value)).toEqual(['t1']);
  });

  it('avisa quando não há template ativo nenhum', async () => {
    await setup({ templates: [aTemplate({ isActive: false })] });

    buttonWith('Nova regra')!.click();
    fixture.detectChanges();

    expect(text()).toContain('Nenhum template ativo');
  });

  it('mostra a recusa da API ao ligar a regra', async () => {
    await setup({ activateFails: 'Ative o template antes de ligar a regra.' });

    buttonWith('Ligar')!.click();


    expect(toasts['error']).toHaveBeenCalledWith(
      'Não foi possível concluir',
      'Ative o template antes de ligar a regra.',
    );
  });

  it('avisa quando o template de uma regra saiu de circulação', async () => {
    await setup({ rules: [aRule({ templateIsActive: false })] });

    expect(text()).toContain('template está fora de circulação');
  });

  it('não pinta "não enviado" como falha', async () => {
    await setup({
      deliveries: [aDelivery({ status: 'Skipped', skipReason: 'NotAllowed' })],
    });


    expect(fixture.componentInstance['statusTone']('Skipped')).toBe('muted');
    expect(fixture.componentInstance['statusTone']('Failed')).toBe('danger');
    expect(text()).toContain('A preferência do contato não permite');
  });

  it('só oferece retry quando a API declara seguro', async () => {
    await setup({
      deliveries: [
        aDelivery({ id: 'd1', status: 'Failed', failureKind: 'Permanent', canRetry: false }),
      ],
    });


    expect(buttonWith('Tentar de novo')).toBeUndefined();
  });

  it('oferece retry na falha temporária e reenvia', async () => {
    await setup({
      deliveries: [
        aDelivery({ id: 'd1', status: 'Failed', failureKind: 'Transient', canRetry: true }),
      ],
    });

    buttonWith('Tentar de novo')!.click();

    expect(service['retry']).toHaveBeenCalledWith('d1');
  });

  it('esconde as ações de escrita de quem só lê', async () => {
    await setup({
      capabilities: ['communication-automations.read', 'communication-templates.read'],
      deliveries: [aDelivery({ status: 'Failed', failureKind: 'Transient', canRetry: true })],
    });

    expect(buttonWith('Nova regra')).toBeUndefined();
    expect(buttonWith('Ligar')).toBeUndefined();
    expect(buttonWith('Tentar de novo')).toBeUndefined();
  });

  it('não mostra endereço nem corpo no histórico', async () => {
    await setup();



    expect(text()).toContain('não guarda o texto da mensagem nem o endereço');
  });

  it('filtra o histórico por estado', async () => {
    await setup();

    fixture.componentInstance['setStatusFilter']('Skipped');

    expect(service['deliveries']).toHaveBeenLastCalledWith({ status: 'Skipped', take: 50 });
  });
});
