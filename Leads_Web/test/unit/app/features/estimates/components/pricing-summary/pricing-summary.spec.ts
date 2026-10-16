import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PricingSummary } from '@features/estimates/components/pricing-summary/pricing-summary';

describe('PricingSummary', () => {
  let fixture: ComponentFixture<PricingSummary>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [PricingSummary] }).compileComponents();
    fixture = TestBed.createComponent(PricingSummary);
  });

  function render(estimate: Record<string, unknown>): string {
    fixture.componentRef.setInput('estimate', estimate);
    fixture.detectChanges();
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  it('shows the chain in the order the calculation happens', () => {

    const text = render({
      currency: 'BRL',
      totalCost: 1000,
      grossPrice: 1300,
      markupPercent: 30,
      discountAmount: 100,
      adjustmentAmount: 50,
      finalPrice: 1250,
    });

    expect(text).toContain('Custo das linhas');
    expect(text).toContain('Preço bruto');
    expect(text).toContain('Desconto');
    expect(text).toContain('Ajuste');
    expect(text).toContain('Preço final');
  });

  it('reads the markup as percentage points, without guessing the unit', () => {


    expect(render({ currency: 'BRL', totalCost: 1000, markupPercent: 30 })).toContain('30%');
    expect(render({ currency: 'BRL', totalCost: 1000, markupPercent: 0.5 })).toContain('0,5%');
  });

  it('hides the steps that are worth zero', () => {

    const text = render({
      currency: 'BRL',
      totalCost: 1000,
      grossPrice: 1000,
      markupPercent: 0,
      discountAmount: 0,
      adjustmentAmount: 0,
      finalPrice: 1000,
    });

    expect(text).not.toContain('Desconto');
    expect(text).not.toContain('Ajuste');
    expect(text).toContain('Sem markup');
    expect(text).toContain('Preço final');
  });

  it('does not compute anything the API did not send', () => {


    const text = render({
      currency: 'BRL',
      totalCost: 1000,
      grossPrice: 1200,
      markupPercent: 20,
      discountAmount: 0,
      adjustmentAmount: 0,
      finalPrice: 999,
    });

    expect(text).toContain('999');
  });
});
