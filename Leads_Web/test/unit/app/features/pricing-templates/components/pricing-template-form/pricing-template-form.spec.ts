import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PricingTemplateForm } from '@features/pricing-templates/components/pricing-template-form/pricing-template-form';

describe('PricingTemplateForm', () => {
  let fixture: ComponentFixture<PricingTemplateForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [PricingTemplateForm] }).compileComponents();
    fixture = TestBed.createComponent(PricingTemplateForm);
    fixture.detectChanges();
  });

  it('should emit backend-ready commercial preset values', () => {
    const submitted = vi.fn();
    fixture.componentInstance.submitted.subscribe(submitted);

    fixture.componentInstance['form'].patchValue({
      name: 'Discovery BI',
      description: 'Oferta recorrente',
      currency: 'brl',
      defaultMarkupPercent: 30,
      defaultDiscountAmount: 100,
      defaultAdjustmentAmount: 50,
    });
    (fixture.componentInstance as unknown as { submit(): void }).submit();

    expect(submitted).toHaveBeenCalledWith({
      name: 'Discovery BI',
      description: 'Oferta recorrente',
      currency: 'BRL',
      defaultMarkupPercent: 0.3,
      defaultDiscountAmount: 100,
      defaultAdjustmentAmount: 50,
    });
  });

  it('should patch existing template as human percent', () => {
    fixture.componentRef.setInput('template', {
      name: 'Suporte mensal',
      currency: 'BRL',
      defaultMarkupPercent: 0.2,
      defaultDiscountAmount: 0,
      defaultAdjustmentAmount: 0,
      isActive: true,
    });
    fixture.detectChanges();

    expect(fixture.componentInstance['form'].controls.defaultMarkupPercent.value).toBe(20);
  });
});
