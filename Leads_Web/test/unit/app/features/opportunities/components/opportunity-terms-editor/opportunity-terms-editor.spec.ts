import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { ToastService } from '@core/services/toast.service';

import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { OpportunityTermsEditor } from '@features/opportunities/components/opportunity-terms-editor/opportunity-terms-editor';

describe('OpportunityTermsEditor', () => {
  let fixture: ComponentFixture<OpportunityTermsEditor>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  const summary = {
    currency: 'BRL',
    hasMixedCurrency: false,
    oneTimeTotal: 15000,
    mrr: 3000,
    arr: 36000,
    tcv: 51000,
    isTcvIndeterminate: false,
    weightedOneTime: 7500,
    weightedMrr: 1500,
    weightedTcv: 25500,
    nonFinancialTermCount: 0,
  };

  async function setup(overrides: Record<string, unknown> = {}): Promise<void> {
    service = {
      terms: vi.fn().mockReturnValue(
        of([
          {
            id: 'term-1',
            label: 'Setup',
            nature: 'OneTime',
            amount: 15000,
            currency: 'BRL',
            sortOrder: 0,
          },
          {
            id: 'term-2',
            label: 'Mensalidade',
            nature: 'Recurring',
            amount: 3000,
            currency: 'BRL',
            frequency: 'Monthly',
            cycleCount: 12,
            sortOrder: 1,
          },
        ]),
      ),
      commercialSummary: vi.fn().mockReturnValue(of(summary)),
      createTerm: vi.fn().mockReturnValue(of({ id: 'term-3' })),
      updateTerm: vi.fn().mockReturnValue(of({ id: 'term-1' })),
      deleteTerm: vi.fn().mockReturnValue(of(void 0)),
      ...overrides,
    };

    await TestBed.configureTestingModule({
      imports: [OpportunityTermsEditor],
      providers: [
        { provide: OpportunitiesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(OpportunityTermsEditor);
    fixture.componentRef.setInput('opportunityId', 'opp-1');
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

  it('lista os termos com natureza, frequência e duração', async () => {
    await setup();

    expect(text()).toContain('Setup');
    expect(text()).toContain('Mensalidade');
    expect(text()).toContain('Único');
    expect(text()).toContain('Mensal');
    expect(text()).toContain('12 ciclo(s)');
  });


  it('mostra o resumo calculado pela API', async () => {
    await setup();

    expect(service['commercialSummary']).toHaveBeenCalledWith('opp-1');
    expect(text()).toContain('MRR');
    expect(text()).toContain('ARR');
    expect(text()).toContain('TCV');
  });


  it('diz "Indeterminado" em vez de somar um TCV que não existe', async () => {
    await setup({
      commercialSummary: vi
        .fn()
        .mockReturnValue(of({ ...summary, tcv: null, isTcvIndeterminate: true })),
    });

    expect(text()).toContain('Indeterminado');
  });

  it('só pergunta o que a natureza do termo precisa', async () => {
    await setup();
    const instance = component<{
      startCreate(): void;
      form: { patchValue(value: Record<string, unknown>): void };
      isRecurring(): boolean;
      isFinancial(): boolean;
    }>();

    instance.startCreate();
    fixture.detectChanges();
    expect(instance.isRecurring()).toBe(false);

    instance.form.patchValue({ nature: 'Recurring' });
    fixture.detectChanges();
    expect(instance.isRecurring()).toBe(true);

    instance.form.patchValue({ nature: 'NonFinancial' });
    fixture.detectChanges();
    expect(instance.isFinancial()).toBe(false);
  });


  it('recusa termo inválido antes de chamar a API', async () => {
    await setup();
    const instance = component<{
      startCreate(): void;
      form: { patchValue(value: Record<string, unknown>): void };
      save(): void;
      formError(): string;
    }>();

    instance.startCreate();
    instance.form.patchValue({ label: 'Mensalidade', nature: 'Recurring', amount: null });
    instance.save();

    expect(service['createTerm']).not.toHaveBeenCalled();
    expect(instance.formError()).toContain('valor maior que zero');
  });

  it('exige a contrapartida de um termo sem cobrança', async () => {
    await setup();
    const instance = component<{
      startCreate(): void;
      form: { patchValue(value: Record<string, unknown>): void };
      save(): void;
      formError(): string;
    }>();

    instance.startCreate();
    instance.form.patchValue({ label: 'Piloto', nature: 'NonFinancial', description: '' });
    instance.save();

    expect(service['createTerm']).not.toHaveBeenCalled();
    expect(instance.formError()).toContain('contrapartida');
  });

  it('envia setup e mensalidade com o formato que a API espera', async () => {
    await setup();
    const instance = component<{
      startCreate(): void;
      form: { patchValue(value: Record<string, unknown>): void };
      save(): void;
    }>();

    instance.startCreate();
    instance.form.patchValue({ label: 'Setup', nature: 'OneTime', amount: 15000 });
    instance.save();

    expect(service['createTerm']).toHaveBeenCalledWith(
      'opp-1',
      expect.objectContaining({
        label: 'Setup',
        nature: 'OneTime',
        amount: 15000,
        frequency: null,
        isIndefinite: false,
      }),
    );

    instance.startCreate();
    instance.form.patchValue({
      label: 'Mensalidade',
      nature: 'Recurring',
      amount: 3000,
      frequency: 'Monthly',
      durationMode: 'indefinite',
    });
    instance.save();

    expect(service['createTerm']).toHaveBeenLastCalledWith(
      'opp-1',
      expect.objectContaining({
        nature: 'Recurring',
        frequency: 'Monthly',
        isIndefinite: true,
        cycleCount: null,
      }),
    );
  });

  it('remove um termo e recarrega a composição', async () => {
    await setup();

    component<{ remove(term: { id: string }): void }>().remove({ id: 'term-1' });

    expect(service['deleteTerm']).toHaveBeenCalledWith('opp-1', 'term-1');
    expect(service['terms']).toHaveBeenCalledTimes(2);
  });
});
