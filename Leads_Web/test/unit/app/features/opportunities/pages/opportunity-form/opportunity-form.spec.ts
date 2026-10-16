import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { CompaniesService } from '@features/companies/services/companies.service';
import { ContactsService } from '@features/contacts/services/contacts.service';

import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { OpportunityFormPage } from '@features/opportunities/pages/opportunity-form/opportunity-form';
import { authStub } from '@testing/auth-stub';

describe('OpportunityFormPage', () => {
  let fixture: ComponentFixture<OpportunityFormPage>;
  let service: {
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
    stages: ReturnType<typeof vi.fn>;
    categories: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  beforeEach(async () => {
    service = {
      create: vi.fn().mockReturnValue(of({ id: 'opp-1' })),
      update: vi.fn().mockReturnValue(of({ id: 'opp-1' })),
      getById: vi.fn(),
      stages: vi
        .fn()
        .mockReturnValue(of([{ id: 'stage-1', name: 'Discovery', sortOrder: 1, isActive: true }])),
      categories: vi.fn().mockReturnValue(of([])),
    };

    await TestBed.configureTestingModule({
      imports: [OpportunityFormPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({}),
              queryParamMap: convertToParamMap({ companyId: 'company-1', contactId: 'contact-1' }),
            },
          },
        },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: ['opportunities.read', 'opportunities.write'],
            user: { id: 'owner-1' },
          }),
        },
        { provide: OpportunitiesService, useValue: service },
        {
          provide: CompaniesService,
          useValue: {
            search: () => of({ items: [{ id: 'company-1', name: 'Cliente SA' }] }),
            getById: (id: string) =>
              of({ id, name: id === 'company-2' ? 'Empresa 2' : 'Cliente SA' }),
          },
        },
        {
          provide: ContactsService,
          useValue: {
            search: () =>
              of({
                items: [
                  { id: 'contact-1', companyId: 'company-1', name: 'Maria Cliente' },
                  { id: 'contact-2', companyId: 'company-2', name: 'João Cliente' },
                ],
              }),
            getById: (id: string) =>
              of({
                id,
                companyId: id === 'contact-2' ? 'company-2' : 'company-1',
                name: 'Contato',
              }),
          },
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: FormErrorMapper, useValue: { applyApiError: vi.fn(), getApiError: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(OpportunityFormPage);
    fixture.detectChanges();
  });

  it('should create opportunity with selected company, contact, stage and current owner fallback', () => {
    fixture.componentInstance['form'].patchValue({
      title: 'Projeto BI',
      companyId: 'company-1',
      primaryContactId: 'contact-1',
      stageId: 'stage-1',
      expectedValue: 12000,
      probability: 70,
      expectedCloseDate: '2026-05-20',
    });

    (fixture.componentInstance as unknown as { save(): void }).save();

    expect(service.create).toHaveBeenCalledWith(
      expect.objectContaining({
        title: 'Projeto BI',
        companyId: 'company-1',
        primaryContactId: 'contact-1',
        stageId: 'stage-1',
        ownerUserId: 'owner-1',
        expectedValue: 12000,
        probability: 0.7,
      }),
    );
    expect(router.navigate).toHaveBeenCalledWith(['/app/opportunities', 'opp-1']);
  });

  it('should summarize required validation errors', () => {
    (fixture.componentInstance as unknown as { save(): void }).save();

    expect(fixture.componentInstance['formErrors']()).toContain(
      'Informe o título da oportunidade.',
    );
    expect(service.create).not.toHaveBeenCalled();
  });

  it('should select the company linked to the primary contact', () => {
    fixture.componentInstance['form'].controls.primaryContactId.setValue('contact-2');

    expect(fixture.componentInstance['form'].controls.companyId.value).toBe('company-2');
  });

  it('should clear a primary contact that does not belong to the selected company', () => {
    fixture.componentInstance['form'].patchValue({
      companyId: 'company-1',
      primaryContactId: 'contact-1',
    });

    fixture.componentInstance['form'].controls.companyId.setValue('company-2');

    expect(fixture.componentInstance['form'].controls.primaryContactId.value).toBe('');
  });



  it('mantém o rascunho ao alternar entre as seções', () => {
    const instance = fixture.componentInstance as unknown as {
      form: { patchValue(value: Record<string, unknown>): void; getRawValue(): { title: string } };
      selectSection(section: string): void;
      activeSection(): string;
    };

    instance.form.patchValue({ title: 'Negócio em rascunho' });
    instance.selectSection('value');
    fixture.detectChanges();

    expect(instance.activeSection()).toBe('value');
    expect(instance.form.getRawValue().title).toBe('Negócio em rascunho');

    instance.selectSection('context');
    fixture.detectChanges();

    expect(instance.form.getRawValue().title).toBe('Negócio em rascunho');
  });



  it('explica que composição e envolvidos abrem depois de salvar, na criação', () => {
    (
      fixture.componentInstance as unknown as { selectSection(section: string): void }
    ).selectSection('value');
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Disponível depois de salvar');
  });
});
