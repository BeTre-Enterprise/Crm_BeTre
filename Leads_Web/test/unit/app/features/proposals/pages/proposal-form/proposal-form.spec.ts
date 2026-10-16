import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { EstimatesService } from '@features/estimates/services/estimates.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';

import { ProposalsService } from '@features/proposals/services/proposals.service';
import { ProposalItemsEditor } from '@features/proposals/components/proposal-items-editor/proposal-items-editor';
import { ProposalFormPage } from '@features/proposals/pages/proposal-form/proposal-form';

describe('ProposalFormPage', () => {
  let fixture: ComponentFixture<ProposalFormPage>;
  let proposals: {
    serviceCatalog: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    createFromEstimate: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
  };

  async function setup(options: { edit?: boolean; estimate?: boolean } = {}): Promise<void> {
    proposals = {
      serviceCatalog: vi.fn().mockReturnValue(of({ items: [{ id: 'svc-1', name: 'Discovery' }] })),
      create: vi.fn().mockReturnValue(of({ id: 'proposal-1' })),
      createFromEstimate: vi.fn().mockReturnValue(of({ id: 'proposal-from-estimate' })),
      update: vi.fn().mockReturnValue(of({ id: 'proposal-1' })),
      getById: vi.fn().mockReturnValue(
        of({
          id: 'proposal-1',
          opportunityId: 'opp-1',
          status: 'Draft',
          currency: 'BRL',
          rowVersion: 'abc',
          markupPercent: 0.2,
          items: [{ title: 'Discovery', quantity: 1, unitPrice: 1000 }],
          sections: [
            {
              id: 'section-1',
              title: 'Premissas',
              content: 'Ambiente disponível.',
              sortOrder: 1,
              isActive: true,
            },
          ],
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [ProposalFormPage],
      providers: [
        provideRouter([{ path: 'app/proposals/:id', component: ProposalFormPage }]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap(options.edit ? { id: 'proposal-1' } : {}),
              queryParamMap: convertToParamMap({
                opportunityId: 'opp-1',
                ...(options.estimate ? { estimateId: 'estimate-1' } : {}),
              }),
            },
          },
        },
        { provide: ProposalsService, useValue: proposals },
        {
          provide: EstimatesService,
          useValue: { getById: () => of({ id: 'estimate-1', version: 1, finalPrice: 1200 }) },
        },
        {
          provide: OpportunitiesService,
          useValue: { search: () => of({ items: [{ id: 'opp-1', title: 'Projeto BI' }] }) },
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: FormErrorMapper,
          useValue: { applyApiError: () => 'Conflito de estado', getApiError: () => null },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ProposalFormPage);
    fixture.detectChanges();
  }

  it('should create proposal for opportunity with commercial items', async () => {
    await setup();
    const instance = fixture.componentInstance as unknown as {
      form: {
        patchValue(value: Record<string, unknown>): void;
        get(path: string): { setValue(value: unknown): void } | null;
      };
      addSection(): void;
      sections: {
        at(index: number): { patchValue(value: Record<string, unknown>): void };
      };
      save(): void;
    };

    instance.form.patchValue({ markupPercent: 20, discountAmount: 50, adjustmentAmount: 10 });
    instance.form.get('items.0.title')?.setValue('Discovery');
    instance.form.get('items.0.quantity')?.setValue(1);
    instance.form.get('items.0.unitPrice')?.setValue(1000);
    instance.addSection();
    instance.sections.at(0).patchValue({
      title: 'Premissas',
      content: 'Ambiente disponível.',
      isActive: true,
    });
    instance.save();

    expect(proposals.create).toHaveBeenCalledWith(
      'opp-1',
      expect.objectContaining({




        markupPercent: 20,
        discountAmount: 50,
        items: [
          expect.objectContaining({ title: 'Discovery', unitPrice: 1000, nature: 'OneTime' }),
        ],
        sections: [
          {
            title: 'Premissas',
            content: 'Ambiente disponível.',
            type: 'RichText',
            sortOrder: 1,
            isActive: true,
          },
        ],
      }),
    );
  });

  it('envia recorrência e contrapartida conforme a natureza de cada item', async () => {


    await setup();
    const instance = fixture.componentInstance as unknown as {
      form: { get(path: string): { setValue(value: unknown): void } | null };
      items: { push(item: unknown): void; at(index: number): { patchValue(v: unknown): void } };
      save(): void;
    };

    instance.form.get('items.0.title')?.setValue('Setup');
    instance.form.get('items.0.quantity')?.setValue(1);
    instance.form.get('items.0.unitPrice')?.setValue(3000);

    instance.items.push(ProposalItemsEditor.createItem());
    instance.items.at(1).patchValue({
      title: 'Sustentação',
      nature: 'Recurring',
      quantity: 1,
      unitPrice: 900,
      recurrenceFrequency: 'Monthly',
      recurrenceInterval: 1,
      recurrenceEnd: 'cycles',
      recurrenceCycleCount: 12,
    });

    instance.items.push(ProposalItemsEditor.createItem());
    instance.items.at(2).patchValue({
      title: 'Piloto assistido',
      description: 'Acompanhamento por 60 dias',
      nature: 'NonFinancial',
      consideration: 'Case',
    });

    instance.save();

    const body = (proposals.create as unknown as { mock: { calls: unknown[][] } }).mock
      .calls[0][1] as {
      items: Record<string, unknown>[];
    };

    expect(body.items).toHaveLength(3);
    expect(body.items[0]).toMatchObject({ nature: 'OneTime', quantity: 1, unitPrice: 3000 });
    expect(body.items[0]['recurrenceFrequency']).toBeUndefined();
    expect(body.items[1]).toMatchObject({
      nature: 'Recurring',
      recurrenceFrequency: 'Monthly',
      recurrenceCycleCount: 12,
      recurrenceEndAt: null,
    });



    expect(body.items[2]).toMatchObject({
      nature: 'NonFinancial',
      quantity: 0,
      unitPrice: 0,
      consideration: 'Case',
    });
  });

  it('should create proposal from estimate preserving backend snapshot', async () => {
    await setup({ estimate: true });

    (fixture.componentInstance as unknown as { createFromEstimate(): void }).createFromEstimate();

    expect(proposals.createFromEstimate).toHaveBeenCalledWith({ estimateId: 'estimate-1' });
  });

  it('should show state conflict feedback when edit fails', async () => {
    await setup({ edit: true });
    proposals.update.mockReturnValue(throwError(() => ({ status: 409 })));

    (fixture.componentInstance as unknown as { save(): void }).save();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Conflito de estado');
  });
});
