import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { ActivitiesService } from '@features/activities/services/activities.service';

import { LeadsService } from '@features/leads/services/leads.service';
import { LeadDetailPage } from '@features/leads/pages/lead-detail/lead-detail';
import { authStub } from '@testing/auth-stub';

describe('LeadDetailPage', () => {
  let fixture: ComponentFixture<LeadDetailPage>;
  let activities: { search: ReturnType<typeof vi.fn> };
  let service: {
    getById: ReturnType<typeof vi.fn>;
    duplicates: ReturnType<typeof vi.fn>;
    assignOwner: ReturnType<typeof vi.fn>;
    markProcessed: ReturnType<typeof vi.fn>;
    discard: ReturnType<typeof vi.fn>;
    convert: ReturnType<typeof vi.fn>;
    conversionSuggestions: ReturnType<typeof vi.fn>;
    merge: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    activities = {
      search: vi.fn().mockReturnValue(
        of({
          items: [{ id: 'activity-1', subject: 'Ligar para Maria', dueAt: '2026-05-10T14:00:00Z' }],
        }),
      ),
    };
    service = {
      getById: vi.fn().mockReturnValue(
        of({
          id: 'lead-1',
          name: 'Maria Cliente',
          email: 'maria@cliente.com',
          message: 'Preciso de BI',
          status: 'Created',
          clientIp: '127.0.0.1',
          createdAt: '2026-05-06T12:00:00Z',
          ownerUserId: 'owner-1',
        }),
      ),
      duplicates: vi
        .fn()
        .mockReturnValue(of({ candidates: [{ id: 'lead-2', displayName: 'Maria duplicada' }] })),
      assignOwner: vi.fn().mockReturnValue(of({ id: 'lead-1', ownerUserId: 'owner-1' })),
      markProcessed: vi.fn().mockReturnValue(of({ id: 'lead-1', status: 'Processed' })),
      discard: vi.fn().mockReturnValue(of({ id: 'lead-1', status: 'Discarded' })),
      convert: vi.fn().mockReturnValue(
        of({
          leadId: 'lead-1',
          companyId: 'company-1',
          contactId: 'contact-1',
          opportunityId: 'opportunity-1',
          companyCreated: true,
          contactCreated: true,
          convertedAt: '2026-05-06T12:00:00Z',
          status: 'Processed',
        }),
      ),
      conversionSuggestions: vi
        .fn()
        .mockReturnValue(of({ leadId: 'lead-1', companies: [], contacts: [] })),
      merge: vi.fn().mockReturnValue(of({ winnerId: 'lead-1', loserId: 'lead-2' })),
    };

    await TestBed.configureTestingModule({
      imports: [LeadDetailPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'lead-1' }) } },
        },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: ['leads.read', 'notes.read', 'timeline.read', 'attachments.read'],
          }),
        },
        { provide: LeadsService, useValue: service },
        { provide: ActivitiesService, useValue: activities },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: UsersLookupService,
          useValue: {
            getOwnerOptions: () =>
              of([{ id: 'owner-1', label: 'Maria Comercial (maria@betre.local)' }]),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(LeadDetailPage);
    fixture.detectChanges();
  });

  it('should render detail and hide write actions for Leitura', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Maria Cliente');
    expect(text).toContain('Maria Comercial');


    expect(text).toContain('não fazem parte do seu acesso');
    expect(text).not.toContain('Qualificar');
    expect(service.getById).toHaveBeenCalledWith('lead-1', false);
  });



  it('mostra o próximo compromisso em aberto no cabeçalho', () => {
    expect(activities.search).toHaveBeenCalledWith(
      expect.objectContaining({ leadId: 'lead-1', status: 'Open', sortBy: 'dueAt' }),
    );
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Ligar para Maria');
  });


  it('consulta duplicados sem esperar um clique', () => {
    expect(service.duplicates).toHaveBeenCalledWith('lead-1');
  });

  it('should require discard reason before calling API', () => {
    (fixture.componentInstance as unknown as { discard(): void }).discard();

    expect(service.discard).not.toHaveBeenCalled();
  });



  it('prepara o assistente com o lead antes de mostrá-lo', () => {
    (fixture.componentInstance as unknown as { openConversion(): void }).openConversion();
    fixture.detectChanges();

    expect(fixture.componentInstance['showWizard']()).toBe(true);
    expect(service.conversionSuggestions).toHaveBeenCalledWith('lead-1');
  });



  it('abre a mesa de comparação com o candidato escolhido', () => {
    (fixture.componentInstance as unknown as { loadDuplicates(): void }).loadDuplicates();
    fixture.detectChanges();

    expect(service.duplicates).toHaveBeenCalledWith('lead-1');

    (
      fixture.componentInstance as unknown as { requestMerge(candidate: unknown): void }
    ).requestMerge({
      id: 'lead-2',
      entityType: 'Lead',
      displayName: 'Maria duplicada',
      matchReasons: ['email'],
      createdAt: '2026-05-01T00:00:00Z',
      confidence: 'Medium',
      recommendedAction: 'Review',
    });
    fixture.detectChanges();

    expect(fixture.componentInstance['mergeCandidate']()?.id).toBe('lead-2');
  });

  it('keeps the loaded lead on screen while it refreshes', () => {



    const component = fixture.componentInstance as unknown as {
      loading: { set(value: boolean): void };
    };
    component.loading.set(true);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).not.toContain('Carregando lead');
    expect(text).toContain('Maria Cliente');
  });
});
