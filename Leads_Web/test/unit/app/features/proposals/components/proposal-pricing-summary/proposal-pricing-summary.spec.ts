import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ProposalPricingSummary } from '@features/proposals/components/proposal-pricing-summary/proposal-pricing-summary';

describe('ProposalPricingSummary', () => {
  let fixture: ComponentFixture<ProposalPricingSummary>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ProposalPricingSummary] }).compileComponents();
    fixture = TestBed.createComponent(ProposalPricingSummary);
  });

  it('should render backend pricing snapshot values', () => {
    fixture.componentRef.setInput('proposal', {
      currency: 'BRL',
      totalCost: 1000,
      markupPercent: 0.25,
      grossPrice: 1250,
      discountAmount: 100,
      adjustmentAmount: 50,
      finalPrice: 1200,
    });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Precificação comercial');
    expect(text).toContain('25%');
    expect(text).toContain('R$');
  });
});
