import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { CompaniesService } from '@features/companies/services/companies.service';
import { CompaniesListPage } from '@features/companies/pages/companies-list/companies-list';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('CompaniesListPage', () => {
  let fixture: ComponentFixture<CompaniesListPage>;
  let service: { search: ReturnType<typeof vi.fn> };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  beforeEach(async () => {
    service = {
      search: vi.fn().mockReturnValue(
        of({
          page: 1,
          pageSize: 20,
          total: 1,
          items: [
            {
              id: 'company-1',
              name: 'Cliente SA',
              tradeName: 'Cliente',
              industry: 'Dados',
              ownerUserId: 'owner-1',
              isArchived: false,
              createdAt: '2026-05-06T12:00:00Z',
            },
          ],
        }),
      ),
    };
    queryParams = new BehaviorSubject(convertToParamMap({ query: 'Cliente' }));

    await TestBed.configureTestingModule({
      imports: [CompaniesListPage],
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
          useValue: authStub({ capabilities: FULL_ACCESS }),
        },
        { provide: CompaniesService, useValue: service },
        {
          provide: UsersLookupService,
          useValue: {
            getOwnerOptions: () => of([{ id: 'owner-1', label: 'Maria Comercial' }]),
          },
        },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(CompaniesListPage);
    fixture.detectChanges();
  });

  it('should render companies with filters and owner labels', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Cliente SA');
    expect(text).toContain('Maria Comercial');
    expect(text).toContain('Ativa');
    expect(service.search).toHaveBeenCalledWith(expect.objectContaining({ query: 'Cliente' }));
  });

  it('should reflect filters in query params', () => {
    fixture.componentInstance['filtersForm'].patchValue({ query: 'BeTre', archived: 'archived' });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ query: 'BeTre', archived: 'archived', page: 1 }),
      }),
    );
  });

  it('should show API error consistently', () => {
    service.search.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({}));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Não foi possível carregar as empresas.',
    );
  });
});
