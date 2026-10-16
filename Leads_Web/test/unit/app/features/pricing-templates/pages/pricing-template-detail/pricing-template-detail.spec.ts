import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { PricingTemplatesService } from '@features/pricing-templates/services/pricing-templates.service';
import { PricingTemplateDetailPage } from '@features/pricing-templates/pages/pricing-template-detail/pricing-template-detail';
import { authStub } from '@testing/auth-stub';

describe('PricingTemplateDetailPage', () => {
  let fixture: ComponentFixture<PricingTemplateDetailPage>;
  let service: { getById: ReturnType<typeof vi.fn>; deactivate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      getById: vi.fn().mockReturnValue(
        of({
          id: 'template-1',
          name: 'Discovery BI',
          currency: 'BRL',
          defaultMarkupPercent: 0.3,
          defaultDiscountAmount: 100,
          defaultAdjustmentAmount: 50,
          isActive: true,
        }),
      ),
      deactivate: vi.fn().mockReturnValue(
        of({
          id: 'template-1',
          name: 'Discovery BI',
          currency: 'BRL',
          isActive: false,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [PricingTemplateDetailPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'template-1' }) } },
        },
        { provide: PricingTemplatesService, useValue: service },
        { provide: AuthService, useValue: authStub({ capabilities: ['catalog.read', 'catalog.write'] }) },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PricingTemplateDetailPage);
    fixture.detectChanges();
  });

  it('should render template detail and active state', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Discovery BI');
    expect(text).toContain('30%');
    expect(text).toContain('Ativo');
  });

  it('should deactivate template with confirmation flow', () => {
    (fixture.componentInstance as unknown as { deactivate(): void }).deactivate();

    expect(service.deactivate).toHaveBeenCalledWith('template-1');
  });
});
