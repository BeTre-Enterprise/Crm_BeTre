import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';
import { CompaniesService } from '@features/companies/services/companies.service';
import { ContactsService } from '@features/contacts/services/contacts.service';
import { LeadsService } from '@features/leads/services/leads.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';

import { ActivitiesService } from '@features/activities/services/activities.service';
import { EntityLinkPicker } from '@features/activities/components/entity-link-picker/entity-link-picker';
import { ActivityFormPage } from '@features/activities/pages/activity-form/activity-form';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('ActivityFormPage', () => {
  let fixture: ComponentFixture<ActivityFormPage>;
  let service: {
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  beforeEach(async () => {
    service = {
      create: vi.fn().mockReturnValue(of({ id: 'a1' })),
      update: vi.fn().mockReturnValue(of({ id: 'a1' })),
      getById: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ActivityFormPage],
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
          useValue: authStub({
            capabilities: ['activities.read', 'activities.write'],
            user: { id: 'owner-1' },
          }),
        },
        { provide: UsersLookupService, useValue: { getOwnerOptions: () => of([]) } },
        {
          provide: CompaniesService,
          useValue: {
            search: () => of({ items: [] }),
            getById: () => of({ id: 'company-1', name: 'Empresa teste' }),
          },
        },
        {
          provide: ContactsService,
          useValue: { search: () => of({ items: [] }), getById: () => of(null) },
        },
        { provide: LeadsService, useValue: { search: () => of({ items: [] }) } },
        {
          provide: OpportunitiesService,
          useValue: { search: () => of({ items: [] }), getById: () => of(null) },
        },
        { provide: ActivitiesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: FormErrorMapper, useValue: { applyApiError: vi.fn(), getApiError: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(ActivityFormPage);
    fixture.detectChanges();
  });

  it('should create activity linked to company and current owner', () => {
    fixture.componentInstance['form'].patchValue({
      type: 'Call',
      subject: 'Ligar sobre proposta',
      dueAt: '2026-05-11T14:00',
      link: {
        leadId: '',
        companyId: 'company-1',
        contactId: '',
        opportunityId: '',
      },
    });

    (fixture.componentInstance as unknown as { save(): void }).save();

    expect(service.create).toHaveBeenCalledWith(
      expect.objectContaining({
        type: 'Call',
        subject: 'Ligar sobre proposta',
        ownerUserId: 'owner-1',
        companyId: 'company-1',
        dueAt: '2026-05-11T17:00:00.000Z',
      }),
    );
    expect(router.navigate).toHaveBeenCalledWith(['/app/activities'], expect.any(Object));
  });

  it('should block invalid form before submit', () => {
    (fixture.componentInstance as unknown as { save(): void }).save();

    expect(service.create).not.toHaveBeenCalled();
    expect(fixture.componentInstance['formErrors']()).toContain(
      'Informe tipo, assunto e data agendada do follow-up.',
    );
  });

  it('should pre-link the activity to the context it was created from', () => {


    const form = (
      fixture.componentInstance as unknown as {
        form: { getRawValue(): { link: Record<string, string> } };
      }
    ).form;

    expect(form.getRawValue().link['companyId']).toBe('company-1');
  });

  it('should refuse an interaction type with no context before calling the API', () => {


    const page = fixture.componentInstance as unknown as {
      form: {
        patchValue(value: Record<string, unknown>): void;
        getRawValue(): Record<string, unknown>;
      };
      save(): void;
      formErrors(): readonly string[];
      requiresContext(): boolean;
    };

    page.form.patchValue({
      type: 'Call',
      subject: 'Ligacao solta',
      dueAt: '2026-05-26T10:00',
      link: { leadId: '', companyId: '', contactId: '', opportunityId: '' },
    });
    fixture.detectChanges();

    expect(page.requiresContext()).toBe(true);

    page.save();

    expect(service.create).not.toHaveBeenCalled();
    expect(page.formErrors()[0]).toContain('vínculo');
  });

  it('should allow a personal task with no context', () => {
    const page = fixture.componentInstance as unknown as {
      form: { patchValue(value: Record<string, unknown>): void };
      save(): void;
      requiresContext(): boolean;
    };

    page.form.patchValue({
      type: 'Task',
      subject: 'Revisar pipeline',
      dueAt: '2026-05-26T10:00',
      link: { leadId: '', companyId: '', contactId: '', opportunityId: '' },
    });
    fixture.detectChanges();

    expect(page.requiresContext()).toBe(false);

    page.save();

    expect(service.create).toHaveBeenCalled();
  });

  it('should send priority, schedule and recurrence with the activity', () => {
    const page = fixture.componentInstance as unknown as {
      form: { patchValue(value: Record<string, unknown>): void };
      save(): void;
    };

    page.form.patchValue({
      type: 'FollowUp',
      subject: 'Follow-up quinzenal',
      priority: 'High',
      dueAt: '2026-05-26T10:00',
      recurrence: 'Weekly',
      recurrenceInterval: 2,
      link: { leadId: '', companyId: 'company-1', contactId: '', opportunityId: '' },
    });
    fixture.detectChanges();

    page.save();

    expect(service.create).toHaveBeenCalledWith(
      expect.objectContaining({
        priority: 'High',
        recurrence: 'Weekly',
        recurrenceInterval: 2,



        timeZoneId: expect.any(String),
      }),
    );
  });

  it('should force interval 1 when the activity does not repeat', () => {
    const page = fixture.componentInstance as unknown as {
      form: { patchValue(value: Record<string, unknown>): void };
      save(): void;
    };

    page.form.patchValue({
      type: 'Task',
      subject: 'Tarefa unica',
      dueAt: '2026-05-26T10:00',
      recurrence: 'None',
      recurrenceInterval: 7,
    });
    fixture.detectChanges();

    page.save();

    expect(service.create).toHaveBeenCalledWith(
      expect.objectContaining({ recurrence: 'None', recurrenceInterval: 1 }),
    );
  });
});

describe('ActivityFormPage edit', () => {
  it('should restore existing commercial links', async () => {
    await TestBed.configureTestingModule({
      imports: [ActivityFormPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ id: 'activity-1' }),
              queryParamMap: convertToParamMap({}),
            },
          },
        },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: FULL_ACCESS, user: { id: 'owner-1' } }),
        },
        { provide: UsersLookupService, useValue: { getOwnerOptions: () => of([]) } },
        {
          provide: CompaniesService,
          useValue: {
            search: () => of({ items: [{ id: 'company-1', name: 'Empresa teste' }] }),
            getById: () => of({ id: 'company-1', name: 'Empresa teste' }),
          },
        },
        {
          provide: ContactsService,
          useValue: {
            search: () =>
              of({ items: [{ id: 'contact-1', name: 'Contato teste', companyId: 'company-1' }] }),
            getById: () => of({ id: 'contact-1', name: 'Contato teste', companyId: 'company-1' }),
          },
        },
        {
          provide: LeadsService,
          useValue: {
            search: () => of({ items: [{ id: 'lead-1', name: 'Lead teste' }] }),
            getById: () => of({ id: 'lead-1', name: 'Lead teste' }),
          },
        },
        {
          provide: OpportunitiesService,
          useValue: {
            search: () =>
              of({
                items: [
                  {
                    id: 'opportunity-1',
                    title: 'Oportunidade teste',
                    companyId: 'company-1',
                    primaryContactId: 'contact-1',
                  },
                ],
              }),
            getById: () =>
              of({
                id: 'opportunity-1',
                title: 'Oportunidade teste',
                companyId: 'company-1',
                primaryContactId: 'contact-1',
              }),
          },
        },
        {
          provide: ActivitiesService,
          useValue: {
            getById: () =>
              of({
                id: 'activity-1',
                type: 'Task',
                subject: 'Follow-up existente',
                dueAt: '2026-06-11T15:12:00Z',
                ownerUserId: 'owner-1',
                leadId: 'lead-1',
                companyId: 'company-1',
                contactId: 'contact-1',
                opportunityId: 'opportunity-1',
              }),
          },
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: FormErrorMapper, useValue: { applyApiError: vi.fn(), getApiError: vi.fn() } },
      ],
    }).compileComponents();

    const editFixture = TestBed.createComponent(ActivityFormPage);
    editFixture.detectChanges();
    await editFixture.whenStable();
    editFixture.detectChanges();

    expect(editFixture.componentInstance['form'].controls.link.value).toEqual({
      leadId: 'lead-1',
      companyId: 'company-1',
      contactId: 'contact-1',
      opportunityId: 'opportunity-1',
    });
    expect(
      editFixture.debugElement
        .query(By.directive(EntityLinkPicker))
        .componentInstance['form'].getRawValue(),
    ).toEqual({
      leadId: 'lead-1',
      companyId: 'company-1',
      contactId: 'contact-1',
      opportunityId: 'opportunity-1',
    });


    const triggers = editFixture.nativeElement.querySelectorAll(
      'button#activity-lead, button#activity-company, button#activity-contact, button#activity-opportunity',
    ) as NodeListOf<HTMLButtonElement>;
    const shown = Array.from(triggers, (trigger) => trigger.textContent?.trim());
    expect(shown).toEqual(['Lead teste', 'Empresa teste', 'Contato teste', 'Oportunidade teste']);
  });
});
