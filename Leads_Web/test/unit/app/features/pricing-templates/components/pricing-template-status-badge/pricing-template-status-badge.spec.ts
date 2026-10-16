import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PricingTemplateStatusBadge } from '@features/pricing-templates/components/pricing-template-status-badge/pricing-template-status-badge';

describe('PricingTemplateStatusBadge', () => {
  let fixture: ComponentFixture<PricingTemplateStatusBadge>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PricingTemplateStatusBadge],
    }).compileComponents();
    fixture = TestBed.createComponent(PricingTemplateStatusBadge);
  });

  it('should render active and inactive states', () => {
    fixture.componentRef.setInput('active', true);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Ativo');

    fixture.componentRef.setInput('active', false);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Inativo');
  });
});
