import { provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { AuthService } from '@core/auth/auth.service';

import { ServiceCatalogService } from '@features/service-catalog/services/service-catalog.service';
import { ServiceCatalogListPage } from '@features/service-catalog/pages/service-catalog-list/service-catalog-list';
import { authStub } from '@testing/auth-stub';

describe('ServiceCatalogListPage', () => {
  let service: { search: ReturnType<typeof vi.fn> };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;

  async function setup(canWrite = true): Promise<ComponentFixture<ServiceCatalogListPage>> {
    TestBed.resetTestingModule();
    queryParams = new BehaviorSubject(convertToParamMap({}));
    service = {
      search: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'svc-1',
              code: 'DEV',
              name: 'Desenvolvimento',
              category: 'Software',
              defaultUnit: 'Hour',
              isActive: true,
            },
          ],
          total: 1,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [ServiceCatalogListPage],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        { provide: ServiceCatalogService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: canWrite ? ['catalog.read', 'catalog.write'] : ['catalog.read'] }),
        },
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: queryParams.asObservable(),
            snapshot: { queryParamMap: queryParams.value },
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(ServiceCatalogListPage);
    fixture.detectChanges();
    return fixture;
  }

  it('renders catalog rows', async () => {
    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('Desenvolvimento');
    expect(fixture.nativeElement.textContent).toContain('Software sob medida');
  });

  it('passes query params as filters', async () => {
    await setup();
    queryParams.next(convertToParamMap({ query: 'api', category: 'Software', isActive: 'true' }));

    expect(service.search).toHaveBeenLastCalledWith(
      expect.objectContaining({ query: 'api', category: 'Software', isActive: true }),
    );
  });

  it('hides write action for read-only users', async () => {
    const fixture = await setup(false);

    expect(fixture.nativeElement.textContent).not.toContain('Novo serviço');
  });

  it('shows api error', async () => {
    const fixture = await setup();
    service.search.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({ query: 'fail' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Não foi possível carregar');
  });
});
