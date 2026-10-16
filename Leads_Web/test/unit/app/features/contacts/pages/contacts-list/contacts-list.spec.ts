
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService } from '@core/users/users-lookup.service';
import { CompaniesService } from '@features/companies/services/companies.service';

import { ContactsService } from '@features/contacts/services/contacts.service';
import { ContactsListPage } from '@features/contacts/pages/contacts-list/contacts-list';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('ContactsListPage', () => {
  let fixture: ComponentFixture<ContactsListPage>;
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
              id: 'contact-1',
              companyId: 'company-1',
              companyName: 'Cliente SA',
              name: 'Maria Cliente',
              email: 'maria@cliente.com',
              title: 'Diretora',
              isPrimary: true,
              ownerUserId: 'owner-1',
              createdAt: '2026-05-06T12:00:00Z',
            },
          ],
        }),
      ),
    };
    queryParams = new BehaviorSubject(convertToParamMap({ companyId: 'company-1' }));

    await TestBed.configureTestingModule({
      imports: [ContactsListPage],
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
          useValue: authStub({ capabilities: FULL_ACCESS, user: { id: 'admin-1' } }),
        },
        { provide: ContactsService, useValue: service },
        {
          provide: CompaniesService,
          useValue: {
            search: () => of({ items: [{ id: 'company-1', name: 'Cliente SA' }] }),
          },
        },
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
    fixture = TestBed.createComponent(ContactsListPage);
    fixture.detectChanges();
  });

  it('should render contacts with company, primary badge and owner label', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Maria Cliente');
    expect(text).toContain('Cliente SA');
    expect(text).toContain('Principal');
    expect(text).toContain('Maria Comercial');
    expect(service.search).toHaveBeenCalledWith(
      expect.objectContaining({ companyId: 'company-1' }),
    );
  });

  it('should reflect filters in query params', () => {
    fixture.componentInstance['filtersForm'].patchValue({ query: 'Maria', companyId: 'company-1' });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ query: 'Maria', companyId: 'company-1', page: 1 }),
      }),
    );
  });

  it('should show API error consistently', () => {
    service.search.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({ query: 'erro' }));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Não foi possível carregar os contatos.',
    );
  });
});
