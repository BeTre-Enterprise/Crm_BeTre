import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { DuplicatePreflightService } from '@shared/dedupe/services/duplicate-preflight.service';
import { CompaniesService } from '@features/companies/services/companies.service';
import { ContactsService } from '@features/contacts/services/contacts.service';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

import { QuickCreateService } from '@features/quick-create/quick-create.service';
import { QuickCreateDrawer } from '@features/quick-create/components/quick-create-drawer';

describe('QuickCreateDrawer', () => {
  let fixture: ComponentFixture<QuickCreateDrawer>;
  let quickCreate: QuickCreateService;
  let companies: { create: ReturnType<typeof vi.fn>; search: ReturnType<typeof vi.fn> };
  let contacts: { create: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    companies = {
      create: vi.fn().mockReturnValue(of({ id: 'company-9', name: 'ONIUM Engenharia' })),

      search: vi.fn().mockReturnValue(of({ items: [], total: 0 })),
    };
    contacts = { create: vi.fn().mockReturnValue(of({ id: 'contact-9', name: 'Allan Jones' })) };

    TestBed.configureTestingModule({
      imports: [QuickCreateDrawer],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authStub({ capabilities: FULL_ACCESS }) },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: CompaniesService, useValue: companies },
        { provide: ContactsService, useValue: contacts },
        {
          provide: DuplicatePreflightService,
          useValue: { company: vi.fn().mockReturnValue(of(null)), contact: vi.fn().mockReturnValue(of(null)) },
        },
      ],
    });

    fixture = TestBed.createComponent(QuickCreateDrawer);
    quickCreate = TestBed.inject(QuickCreateService);
    fixture.detectChanges();
  });

  afterEach(() => TestBed.resetTestingModule());

  function fill(controlId: string, value: string): void {
    const input = fixture.nativeElement.querySelector(`#${controlId}`) as HTMLInputElement;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  it('shows nothing until someone asks to create', () => {
    expect(fixture.nativeElement.querySelector('[role="dialog"]')).toBeNull();
  });

  it('creates a company with the same payload the full page sends', () => {
    quickCreate.open('company');
    fixture.detectChanges();

    fill('quick-company-name', 'ONIUM Engenharia');
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit'),
    );
    fixture.detectChanges();



    expect(companies.create).toHaveBeenCalledWith({
      name: 'ONIUM Engenharia',
      tradeName: null,
      cnpj: null,
      website: null,
      industry: null,
      sizeRange: null,
      notes: null,
      ownerUserId: null,
      rowVersion: null,
    });
  });

  it('does not ask again for what the origin screen already knows', () => {


    quickCreate.open('contact', { companyId: 'company-1', companyName: 'ONIUM' });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#quick-contact-company')).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('ONIUM');

    fill('quick-contact-name', 'Allan Jones');
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit'),
    );

    expect(contacts.create).toHaveBeenCalledWith(
      expect.objectContaining({ companyId: 'company-1', name: 'Allan Jones' }),
    );
  });

  it('asks for the company when the origin does not know it', () => {
    quickCreate.open('contact');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('app-company-select')).not.toBeNull();
  });

  it('lets the person stay where they were, and does not navigate on its own', () => {


    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    quickCreate.open('company');
    fixture.detectChanges();
    fill('quick-company-name', 'ONIUM Engenharia');
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit'),
    );
    fixture.detectChanges();

    expect(navigate).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('ONIUM Engenharia');

    const stay = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ).find((button) => (button as HTMLButtonElement).textContent?.includes('Continuar')) as
      | HTMLButtonElement
      | undefined;
    stay?.click();
    fixture.detectChanges();

    expect(navigate).not.toHaveBeenCalled();
    expect(quickCreate.isOpen()).toBe(false);
  });

  it('opens the new record when the person asks for it', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    quickCreate.open('company');
    fixture.detectChanges();
    fill('quick-company-name', 'ONIUM Engenharia');
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit'),
    );
    fixture.detectChanges();

    const open = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ).find((button) => (button as HTMLButtonElement).textContent?.includes('Abrir agora')) as
      | HTMLButtonElement
      | undefined;
    open?.click();

    expect(navigate).toHaveBeenCalledWith('/app/companies/company-9');
  });

  it('refuses to send an incomplete record', () => {
    quickCreate.open('company');
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit'),
    );
    fixture.detectChanges();

    expect(companies.create).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Informe o nome da empresa');
  });
});
