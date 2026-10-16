import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import type { Capability, CommunicationTemplateDto } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { authStub } from '@testing/auth-stub';

import { CommunicationAdminService } from '@features/communication/services/communication-admin.service';
import { CommunicationTemplatesPage } from '@features/communication/pages/templates-list/templates-list';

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

describe('CommunicationTemplatesPage', () => {
  let fixture: ComponentFixture<CommunicationTemplatesPage>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  async function setup(
    options: {
      capabilities?: Capability[];
      templates?: CommunicationTemplateDto[];
      createFails?: string;
    } = {},
  ): Promise<void> {
    service = {
      listTemplates: vi.fn().mockReturnValue(of(options.templates ?? [aTemplate()])),
      createTemplate: vi
        .fn()
        .mockImplementation(() =>
          options.createFails
            ? throwError(() => ({ error: { message: options.createFails } }))
            : of(aTemplate()),
        ),
    };

    await TestBed.configureTestingModule({
      imports: [CommunicationTemplatesPage],
      providers: [
        provideRouter([]),
        { provide: CommunicationAdminService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn(), info: vi.fn() } },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: options.capabilities ?? [
              'communication-templates.read',
              'communication-templates.write',
            ],
          }),
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CommunicationTemplatesPage);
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

  it('separa o que está em uso do que saiu de circulação', async () => {
    await setup({
      templates: [
        aTemplate({ id: 't1' }),
        aTemplate({ id: 't2', name: 'Antigo', isActive: false }),
      ],
    });

    expect(fixture.componentInstance['active']().map((t) => t.id)).toEqual(['t1']);
    expect(fixture.componentInstance['inactive']().map((t) => t.id)).toEqual(['t2']);
    expect(text()).toContain('Fora de circulação');
  });

  it('avisa quando nenhum template está ativo', async () => {
    await setup({ templates: [aTemplate({ isActive: false })] });


    expect(text()).toContain('Nenhum template ativo');
  });

  it('esconde o assunto no WhatsApp', async () => {
    await setup();

    buttonWith('Novo template')!.click();
    fixture.componentInstance['form'].controls.channel.setValue('WhatsApp');
    fixture.detectChanges();


    expect(fixture.componentInstance['subjectEnabled']()).toBe(false);
  });

  it('recusa e-mail sem assunto antes de chamar a API', async () => {
    await setup();

    buttonWith('Novo template')!.click();
    fixture.detectChanges();

    const form = fixture.componentInstance['form'];
    form.patchValue({ code: 'x', name: 'X', body: 'Corpo', subject: '' });
    buttonWith('Criar template')!.click();

    expect(service['createTemplate']).not.toHaveBeenCalled();
  });

  it('cria sempre com finalidade de relacionamento comercial', async () => {
    await setup();

    buttonWith('Novo template')!.click();
    fixture.detectChanges();

    fixture.componentInstance['form'].patchValue({
      code: 'aniversario',
      name: 'Aniversário',
      subject: 'Parabéns',
      body: 'Olá {{ contato.nome }}',
      variables: 'contato.nome',
    });
    buttonWith('Criar template')!.click();



    expect(service['createTemplate'].mock.calls[0][0]).toMatchObject({
      purpose: 'CommercialRelationship',
      variables: ['contato.nome'],
    });
  });

  it('mostra a recusa da API em vez de um erro genérico', async () => {
    await setup({ createFails: 'O texto usa variaveis que nao foram declaradas: nmoe.' });

    buttonWith('Novo template')!.click();
    fixture.detectChanges();

    fixture.componentInstance['form'].patchValue({
      code: 'x',
      name: 'X',
      subject: 'Oi',
      body: 'Olá {{ nmoe }}',
    });
    buttonWith('Criar template')!.click();
    fixture.detectChanges();

    expect(text()).toContain('nmoe');
  });

  it('esconde a criação de quem só lê', async () => {
    await setup({ capabilities: ['communication-templates.read'] });

    expect(buttonWith('Novo template')).toBeUndefined();
  });
});
