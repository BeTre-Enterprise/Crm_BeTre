import type { Capability } from '@core/api/generated';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';

import { PricingTemplatesService } from '@features/pricing-templates/services/pricing-templates.service';
import { PricingTemplatesListPage } from '@features/pricing-templates/pages/pricing-templates-list/pricing-templates-list';
import { authStub } from '@testing/auth-stub';

describe('PricingTemplatesListPage', () => {
  let fixture: ComponentFixture<PricingTemplatesListPage>;
  let service: { search: ReturnType<typeof vi.fn> };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  async function setup(capabilities: readonly Capability[] = ['catalog.read', 'catalog.write']): Promise<void> {
    service = {
      search: vi.fn().mockReturnValue(
        of({
          page: 1,
          pageSize: 20,
          total: 1,
          items: [
            {
              id: 'template-1',
              name: 'Discovery BI',
              currency: 'BRL',
              defaultMarkupPercent: 0.3,
              defaultDiscountAmount: 100,
              defaultAdjustmentAmount: 50,
              isActive: true,
              createdAt: '2026-05-10T12:00:00Z',
            },
          ],
        }),
      ),
    };
    queryParams = new BehaviorSubject(convertToParamMap({ isActive: 'true' }));

    await TestBed.configureTestingModule({
      imports: [PricingTemplatesListPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: queryParams.asObservable(),
            snapshot: { queryParamMap: convertToParamMap({}) },
          },
        },
        {
          provide: AuthService,
          useValue: authStub({ capabilities }),
        },
        { provide: PricingTemplatesService, useValue: service },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(PricingTemplatesListPage);
    fixture.detectChanges();
  }

  afterEach(() => TestBed.resetTestingModule());

  it('should render templates with commercial values and status', async () => {
    await setup();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Discovery BI');
    expect(text).toContain('30%');
    expect(text).toContain('Ativo');
    expect(service.search).toHaveBeenCalledWith(expect.objectContaining({ isActive: true }));
  });

  it('should reflect filters in query params', async () => {
    await setup();
    fixture.componentInstance['filters'].patchValue({ query: 'BI', isActive: 'false' });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ query: 'BI', isActive: 'false', page: 1 }),
      }),
    );
  });

  it('should hide write actions for Leitura role', async () => {
    await setup(['catalog.read']);

    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Novo template');
  });

  it('should show API error consistently', async () => {
    await setup();
    service.search.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({}));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Não foi possível carregar os templates de preço.',
    );
  });
});
