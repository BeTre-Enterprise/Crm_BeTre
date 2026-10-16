import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import type {
  Capability,
  CommunicationTemplateDto,
  CommunicationTemplatePreviewDto,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { authStub } from '@testing/auth-stub';

import { CommunicationAdminService } from '@features/communication/services/communication-admin.service';
import { CommunicationTemplateDetailPage } from '@features/communication/pages/template-detail/template-detail';

function aTemplate(overrides: Partial<CommunicationTemplateDto> = {}): CommunicationTemplateDto {
  return {
    id: 't1',
    code: 'aniversario',
    name: 'Aniversário',
    category: 'PersonBirthday',
    channel: 'Email',
    purpose: 'CommercialRelationship',
    isActive: false,
    currentRevisionNumber: 1,
    currentRevision: {
      id: 'rev1',
      number: 1,
      subject: 'Feliz aniversário!',
      body: 'Olá {{ contato.primeiroNome }}.',
      variables: ['contato.primeiroNome'],
      createdAt: '2026-05-01T10:00:00Z',
    },
    createdAt: '2026-05-01T10:00:00Z',
    ...overrides,
  };
}

describe('CommunicationTemplateDetailPage', () => {
  let fixture: ComponentFixture<CommunicationTemplateDetailPage>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  async function setup(
    options: {
      capabilities?: Capability[];
      template?: CommunicationTemplateDto;
      preview?: CommunicationTemplatePreviewDto;
    } = {},
  ): Promise<void> {
    service = {
      getTemplate: vi.fn().mockReturnValue(of(options.template ?? aTemplate())),
      revisions: vi.fn().mockReturnValue(of([])),
      addRevision: vi.fn().mockReturnValue(of(aTemplate({ currentRevisionNumber: 2 }))),
      activateTemplate: vi.fn().mockReturnValue(of(aTemplate({ isActive: true }))),
      deactivateTemplate: vi.fn().mockReturnValue(of(aTemplate({ isActive: false }))),
      preview: vi.fn().mockReturnValue(
        of(
          options.preview ?? {
            rendered: true,
            subject: 'Feliz aniversário!',
            body: 'Olá Ana.',
            htmlBody: 'Olá Ana.',
            failure: 'None' as const,
            offending: [],
            variables: ['contato.primeiroNome'],
          },
        ),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [CommunicationTemplateDetailPage],
      providers: [
        provideRouter([]),
        { provide: CommunicationAdminService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn(), info: vi.fn() } },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: new Map([['id', 't1']]) } },
        },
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

    fixture = TestBed.createComponent(CommunicationTemplateDetailPage);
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

  it('deixa claro que o preview não é um envio', async () => {
    await setup();


    expect(text()).toContain('Não é um envio');
    expect(text()).toContain('nenhum dado de contato real é lido');
  });

  it('abre os campos de preview vazios', async () => {
    await setup();



    expect(fixture.componentInstance['previewValues']()).toEqual({ 'contato.primeiroNome': '' });
  });

  it('mostra qual variável faltou em vez de um erro genérico', async () => {
    await setup({
      preview: {
        rendered: false,
        subject: null,
        body: null,
        htmlBody: null,
        failure: 'MissingVariable',
        offending: ['contato.primeiroNome'],
        variables: ['contato.primeiroNome'],
      },
    });

    buttonWith('Gerar preview')!.click();
    fixture.detectChanges();

    expect(text()).toContain('Faltou valor para estas variáveis');
    expect(text()).toContain('contato.primeiroNome');
  });

  it('avisa quando o template usa variável que a automação não preenche', async () => {
    await setup({
      template: aTemplate({
        currentRevision: {
          id: 'rev1',
          number: 1,
          subject: 'Oi',
          body: 'Olá {{ contato.apelido }}.',
          variables: ['contato.apelido'],
          createdAt: '2026-05-01T10:00:00Z',
        },
      }),
    });


    expect(text()).toContain('A automação não sabe preencher');
    expect(text()).toContain('contato.apelido');
  });

  it('salva o conteúdo como revisão nova', async () => {
    await setup();

    buttonWith('Salvar como nova revisão')!.click();

    expect(service['addRevision']).toHaveBeenCalledTimes(1);
    expect(service['addRevision'].mock.calls[0][1]).toMatchObject({
      subject: 'Feliz aniversário!',
      variables: ['contato.primeiroNome'],
    });
  });

  it('esconde a edição de quem só lê, sem esconder o conteúdo', async () => {
    await setup({ capabilities: ['communication-templates.read'] });

    expect(buttonWith('Salvar como nova revisão')).toBeUndefined();
    expect(buttonWith('Ativar')).toBeUndefined();


    expect(text()).toContain('Olá {{ contato.primeiroNome }}.');
  });

  it('oferece ativar quando inativo e tirar de circulação quando ativo', async () => {
    await setup();
    expect(buttonWith('Ativar')).toBeDefined();

    TestBed.resetTestingModule();
    await setup({ template: aTemplate({ isActive: true }) });
    expect(buttonWith('Tirar de circulação')).toBeDefined();
  });
});
