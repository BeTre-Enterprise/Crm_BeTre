import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import type { ImportantDateDto } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import type { Capability } from '@core/api/generated';
import { authStub } from '@testing/auth-stub';

import { RelationshipService } from '@shared/relationship/services/relationship.service';
import { ImportantDatesPanel } from '@shared/relationship/components/important-dates-panel/important-dates-panel';

function aDate(overrides: Partial<ImportantDateDto> = {}): ImportantDateDto {
  return {
    id: 'd1',
    contactId: 'contact-1',
    companyId: null,
    type: 'PersonBirthday',
    label: null,
    day: 12,
    month: 5,
    year: null,
    isActive: true,
    source: 'crm',
    nextOccurrence: '2027-05-12T00:00:00Z',
    createdAt: '2026-05-01T10:00:00Z',
    updatedAt: null,
    ...overrides,
  };
}

describe('ImportantDatesPanel', () => {
  let fixture: ComponentFixture<ImportantDatesPanel>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  async function setup(
    options: {
      capabilities?: Capability[];
      owner?: 'Contact' | 'Company';
      dates?: ImportantDateDto[];
    } = {},
  ): Promise<void> {
    const dates = options.dates ?? [aDate()];

    service = {
      contactDates: vi.fn().mockReturnValue(of(dates)),
      companyDates: vi.fn().mockReturnValue(of(dates)),
      addContactDate: vi.fn().mockReturnValue(of(aDate({ id: 'd2' }))),
      addCompanyDate: vi.fn().mockReturnValue(of(aDate({ id: 'd2' }))),
      deactivateDate: vi.fn().mockReturnValue(of(undefined)),
      reactivateDate: vi.fn().mockReturnValue(of(undefined)),
    };

    await TestBed.configureTestingModule({
      imports: [ImportantDatesPanel],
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

    fixture = TestBed.createComponent(ImportantDatesPanel);
    fixture.componentRef.setInput('owner', options.owner ?? 'Contact');
    fixture.componentRef.setInput('ownerId', 'contact-1');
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

  it('carrega as datas do dono certo', async () => {
    await setup({ owner: 'Company' });

    expect(service['companyDates']).toHaveBeenCalledWith('contact-1');
    expect(service['contactDates']).not.toHaveBeenCalled();
  });

  it('mostra a data sem inventar um ano que ninguém informou', async () => {
    await setup({ dates: [aDate({ day: 12, month: 5, year: null })] });

    expect(text()).toContain('12 de maio');


    expect(text()).not.toContain('de 19');
  });

  it('cadastra aniversário sem exigir o ano', async () => {
    await setup();

    buttonWith('Adicionar data')!.click();
    fixture.detectChanges();


    buttonWith('Salvar data')!.click();

    expect(service['addContactDate']).toHaveBeenCalledTimes(1);
    expect(service['addContactDate'].mock.calls[0][1]).toMatchObject({ year: null });
  });

  it('oferece 29 de fevereiro', async () => {
    await setup();

    buttonWith('Adicionar data')!.click();
    fixture.detectChanges();

    fixture.componentInstance['form'].controls.month.setValue('2');
    fixture.detectChanges();

    const days = fixture.componentInstance['dayOptions']().map((option) => option.value);



    expect(days).toContain('29');
  });

  it('não deixa um 31 sobreviver à troca para um mês de 30 dias', async () => {
    await setup();

    buttonWith('Adicionar data')!.click();
    fixture.detectChanges();

    const form = fixture.componentInstance['form'];
    form.controls.month.setValue('1');
    form.controls.day.setValue('31');
    form.controls.month.setValue('4');
    fixture.detectChanges();

    expect(form.controls.day.value).toBe('30');
  });

  it('esconde as ações de escrita de quem não pode escrever', async () => {
    await setup({ capabilities: ['contacts.read'] });

    expect(buttonWith('Adicionar data')).toBeUndefined();
    expect(buttonWith('Desativar')).toBeUndefined();
  });

  it('exige a capability do dono para cadastrar', async () => {


    await setup({ owner: 'Company', capabilities: ['contacts.read', 'contacts.write'] });

    expect(buttonWith('Adicionar data')).toBeUndefined();
  });

  it('mantém as datas desativadas legíveis atrás de uma revelação', async () => {
    await setup({
      dates: [aDate(), aDate({ id: 'd9', isActive: false, day: 3, month: 8 })],
    });


    expect(text()).toContain('1 data(s) desativada(s)');
    expect(text()).not.toContain('03 de agosto');

    buttonWith('data(s) desativada(s)')!.click();
    fixture.detectChanges();

    expect(text()).toContain('03 de agosto');
    expect(buttonWith('Reativar')).toBeDefined();
  });

  it('recarrega a lista depois de desativar', async () => {
    await setup();

    buttonWith('Desativar')!.click();

    expect(service['deactivateDate']).toHaveBeenCalledWith('d1');
    expect(service['contactDates']).toHaveBeenCalledTimes(2);
  });
});
