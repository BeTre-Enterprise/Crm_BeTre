import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { CompaniesService } from '@features/companies/services/companies.service';
import { CompanyFormPage } from '@features/companies/pages/company-form/company-form';
import { authStub } from '@testing/auth-stub';

describe('CompanyFormPage', () => {
  let fixture: ComponentFixture<CompanyFormPage>;
  let service: {
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  beforeEach(async () => {
    service = {
      create: vi.fn().mockReturnValue(of({ id: 'company-1', name: 'Cliente SA' })),
      update: vi.fn().mockReturnValue(of({ id: 'company-1', name: 'Cliente SA' })),
      getById: vi.fn().mockReturnValue(of(null)),
    };

    await TestBed.configureTestingModule({
      imports: [CompanyFormPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({}) } },
        },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: ['companies.read', 'companies.write'], user: { id: 'owner-1' } }),
        },
        { provide: CompaniesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn() } },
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
    fixture = TestBed.createComponent(CompanyFormPage);
    fixture.detectChanges();
  });

  it('should create company with form data', () => {
    fixture.componentInstance['form'].patchValue({ name: 'Cliente SA', industry: 'Dados' });
    (fixture.componentInstance as unknown as { save(): void }).save();

    expect(service.create).toHaveBeenCalledWith(
      expect.objectContaining({ name: 'Cliente SA', ownerUserId: 'owner-1' }),
    );
    expect(router.navigate).toHaveBeenCalledWith(['/app/companies', 'company-1']);
  });

  it('should show validation summary when name is missing', () => {
    (fixture.componentInstance as unknown as { save(): void }).save();
    fixture.detectChanges();

    expect(service.create).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Informe o nome da empresa e revise os campos destacados.',
    );
  });
});
