import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { PricingTemplatesService } from '@features/pricing-templates/services/pricing-templates.service';
import { PricingTemplateSelect } from '@features/pricing-templates/components/pricing-template-select/pricing-template-select';

describe('PricingTemplateSelect', () => {
  let fixture: ComponentFixture<PricingTemplateSelect>;
  let service: { search: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      search: vi
        .fn()
        .mockReturnValue(
          of({ items: [{ id: 'template-1', name: 'Discovery BI', currency: 'BRL' }] }),
        ),
    };

    await TestBed.configureTestingModule({
      imports: [PricingTemplateSelect],
      providers: [{ provide: PricingTemplatesService, useValue: service }],
    }).compileComponents();

    fixture = TestBed.createComponent(PricingTemplateSelect);
    fixture.detectChanges();
  });

  it('should load active pricing templates for selection', () => {
    expect(service.search).toHaveBeenCalledWith(
      expect.objectContaining({ isActive: true, pageSize: 100 }),
    );

    (fixture.nativeElement.querySelector('.listbox__trigger') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Discovery BI');
  });
});
