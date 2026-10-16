
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { CompaniesService } from '@features/companies/services/companies.service';

import { ContactsService } from '@features/contacts/services/contacts.service';
import { ContactFormPage } from '@features/contacts/pages/contact-form/contact-form';
import { authStub } from '@testing/auth-stub';

describe('ContactFormPage', () => {
  let fixture: ComponentFixture<ContactFormPage>;
  let service: {
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  beforeEach(async () => {
    service = {
      create: vi.fn().mockReturnValue(of({ id: 'contact-1' })),
      update: vi.fn().mockReturnValue(of({ id: 'contact-1' })),
      getById: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ContactFormPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({}),
              queryParamMap: convertToParamMap({ companyId: 'company-1' }),
            },
          },
        },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: ['contacts.read', 'contacts.write'], user: { id: 'owner-1' } }),
        },
        { provide: ContactsService, useValue: service },
        {
          provide: CompaniesService,
          useValue: { search: () => of({ items: [{ id: 'company-1', name: 'Cliente SA' }] }) },
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: FormErrorMapper, useValue: { applyApiError: vi.fn(), getApiError: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(ContactFormPage);
    fixture.detectChanges();
  });

  it('should create contact with selected company and current owner fallback', () => {
    fixture.componentInstance['form'].patchValue({
      companyId: 'company-1',
      name: 'Maria Cliente',
      email: 'maria@cliente.com',
    });

    (fixture.componentInstance as unknown as { save(): void }).save();

    expect(service.create).toHaveBeenCalledWith(
      expect.objectContaining({
        companyId: 'company-1',
        name: 'Maria Cliente',
        email: 'maria@cliente.com',
        ownerUserId: 'owner-1',
      }),
    );
    expect(router.navigate).toHaveBeenCalledWith(['/app/contacts', 'contact-1']);
  });

  it('should summarize required validation errors', () => {
    (fixture.componentInstance as unknown as { save(): void }).save();

    expect(fixture.componentInstance['formErrors']()).toContain('Informe o nome do contato.');
    expect(service.create).not.toHaveBeenCalled();
  });
});
