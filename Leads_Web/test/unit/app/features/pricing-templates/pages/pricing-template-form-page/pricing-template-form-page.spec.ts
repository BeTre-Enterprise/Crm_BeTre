import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { ToastService } from '@core/services/toast.service';

import { PricingTemplatesService } from '@features/pricing-templates/services/pricing-templates.service';
import { PricingTemplateFormPage } from '@features/pricing-templates/pages/pricing-template-form-page/pricing-template-form-page';

describe('PricingTemplateFormPage', () => {
  let fixture: ComponentFixture<PricingTemplateFormPage>;
  let service: {
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
  };

  async function setup(edit = false): Promise<void> {
    service = {
      create: vi.fn().mockReturnValue(of({ id: 'template-1' })),
      update: vi.fn().mockReturnValue(of({ id: 'template-1' })),
      getById: vi.fn().mockReturnValue(
        of({
          id: 'template-1',
          name: 'Discovery BI',
          currency: 'BRL',
          defaultMarkupPercent: 0.2,
          defaultDiscountAmount: 0,
          defaultAdjustmentAmount: 0,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [PricingTemplateFormPage],
      providers: [
        provideRouter([{ path: 'app/pricing-templates/:id', component: PricingTemplateFormPage }]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap(edit ? { id: 'template-1' } : {}) } },
        },
        { provide: PricingTemplatesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PricingTemplateFormPage);
    fixture.detectChanges();
  }

  it('should create pricing template', async () => {
    await setup();

    (fixture.componentInstance as unknown as { save(body: object): void }).save({
      name: 'Discovery BI',
      currency: 'BRL',
      defaultMarkupPercent: 0.3,
      defaultDiscountAmount: 100,
      defaultAdjustmentAmount: 50,
    });

    expect(service.create).toHaveBeenCalledWith(expect.objectContaining({ name: 'Discovery BI' }));
  });

  it('should update pricing template', async () => {
    await setup(true);

    (fixture.componentInstance as unknown as { save(body: object): void }).save({
      name: 'Discovery BI',
      currency: 'BRL',
      defaultMarkupPercent: 0.3,
    });

    expect(service.update).toHaveBeenCalledWith(
      'template-1',
      expect.objectContaining({ name: 'Discovery BI' }),
    );
  });

  it('should show save errors', async () => {
    await setup();
    service.create.mockReturnValue(throwError(() => new Error('api')));

    (fixture.componentInstance as unknown as { save(body: object): void }).save({
      name: 'Invalid',
      currency: 'BRL',
    });
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Não foi possível salvar o template de preço.',
    );
  });
});
