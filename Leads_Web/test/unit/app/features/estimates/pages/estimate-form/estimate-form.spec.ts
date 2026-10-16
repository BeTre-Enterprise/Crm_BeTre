import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { RateCardService } from '@features/rate-card/services/rate-card.service';

import { EstimatesService } from '@features/estimates/services/estimates.service';
import { EstimateFormPage } from '@features/estimates/pages/estimate-form/estimate-form';

describe('EstimateFormPage', () => {
  let fixture: ComponentFixture<EstimateFormPage>;
  let estimates: {
    laborRoles: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
  };
  let rateCard: {
    getCurrentRate: ReturnType<typeof vi.fn>;
  };

  async function setup(edit = false): Promise<void> {
    estimates = {
      laborRoles: vi.fn().mockReturnValue(of({ items: [{ id: 'role-1', name: 'Dev Senior' }] })),
      create: vi.fn().mockReturnValue(of({ id: 'estimate-1' })),
      update: vi.fn().mockReturnValue(of({ id: 'estimate-1' })),
      getById: vi.fn().mockReturnValue(
        of({
          id: 'estimate-1',
          opportunityId: 'opp-1',
          status: 'Draft',
          currency: 'BRL',
          rowVersion: 'abc',
          lines: [{ laborRoleId: 'role-1', description: 'Build', hours: 10 }],
          assumptions: [{ text: 'Acesso liberado' }],
          outOfScope: [{ text: 'Licencas' }],
        }),
      ),
    };
    rateCard = {
      getCurrentRate: vi.fn().mockReturnValue(of({ id: 'rate-1', hourlyRate: 120 })),
    };

    await TestBed.configureTestingModule({
      imports: [EstimateFormPage],
      providers: [
        provideRouter([{ path: 'app/estimates/:id', component: EstimateFormPage }]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap(edit ? { id: 'estimate-1' } : {}),
              queryParamMap: convertToParamMap({ opportunityId: 'opp-1' }),
            },
          },
        },
        { provide: EstimatesService, useValue: estimates },
        { provide: RateCardService, useValue: rateCard },
        {
          provide: OpportunitiesService,
          useValue: {
            search: () => of({ items: [] }),
            getById: () => of({ id: 'opp-1', title: 'Oportunidade teste' }),
            getByIdSilently: () => of({ id: 'opp-1', title: 'Oportunidade teste' }),
          },
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: FormErrorMapper,
          useValue: { applyApiError: () => 'Conflito de rowVersion', getApiError: () => null },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EstimateFormPage);
    fixture.detectChanges();
  }

  it('should create estimate from opportunity with lines', async () => {
    await setup();
    const instance = fixture.componentInstance as unknown as {
      form: {
        patchValue(value: Record<string, unknown>): void;
        get(path: string): { setValue(value: unknown): void } | null;
      };
      save(): void;
    };

    instance.form.patchValue({ currency: 'BRL', markupPercent: 20, discountAmount: 10 });
    instance.form.get('lines.0.laborRoleId')?.setValue('role-1');
    instance.form.get('lines.0.hours')?.setValue(10);
    instance.save();

    expect(rateCard.getCurrentRate).toHaveBeenCalledWith('role-1', expect.any(String), 'BRL');
    expect(estimates.create).toHaveBeenCalledWith(
      'opp-1',
      expect.objectContaining({
        currency: 'BRL',
        lines: [expect.objectContaining({ laborRoleId: 'role-1', hours: 10 })],
      }),
    );
  });

  it('sends the markup in the unit the field asks for', async () => {


    await setup();
    const instance = fixture.componentInstance as unknown as {
      form: {
        patchValue(value: Record<string, unknown>): void;
        get(path: string): { setValue(value: unknown): void } | null;
      };
      save(): void;
    };

    instance.form.patchValue({ currency: 'BRL', markupPercent: 20 });
    instance.form.get('lines.0.laborRoleId')?.setValue('role-1');
    instance.form.get('lines.0.hours')?.setValue(10);
    instance.save();

    expect(estimates.create).toHaveBeenCalledWith(
      'opp-1',
      expect.objectContaining({ markupPercent: 20 }),
    );
  });

  it('keeps a markup below one per cent as the user typed it', async () => {


    await setup();
    const instance = fixture.componentInstance as unknown as {
      form: {
        patchValue(value: Record<string, unknown>): void;
        get(path: string): { setValue(value: unknown): void } | null;
      };
      save(): void;
    };

    instance.form.patchValue({ currency: 'BRL', markupPercent: 0.5 });
    instance.form.get('lines.0.laborRoleId')?.setValue('role-1');
    instance.form.get('lines.0.hours')?.setValue(10);
    instance.save();

    expect(estimates.create).toHaveBeenCalledWith(
      'opp-1',
      expect.objectContaining({ markupPercent: 0.5 }),
    );
  });

  it('should show rowVersion conflict feedback when update fails', async () => {
    await setup(true);
    estimates.update.mockReturnValue(throwError(() => ({ status: 409 })));

    (fixture.componentInstance as unknown as { save(): void }).save();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Conflito de rowVersion');
  });

  it('should block save when selected labor role has no current rate', async () => {
    await setup();
    rateCard.getCurrentRate.mockReturnValue(throwError(() => ({ status: 404 })));

    const instance = fixture.componentInstance as unknown as {
      form: {
        get(path: string): { setValue(value: unknown): void } | null;
      };
      save(): void;
    };

    instance.form.get('lines.0.laborRoleId')?.setValue('role-1');
    instance.form.get('lines.0.hours')?.setValue(10);
    instance.save();
    fixture.detectChanges();

    expect(estimates.create).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Tabela de preços');
  });
});
