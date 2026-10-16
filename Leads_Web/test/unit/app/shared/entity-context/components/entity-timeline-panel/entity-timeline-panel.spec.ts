import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

import { EntityTimelineService } from '@shared/entity-context/services/timeline.service';
import { EntityTimelinePanel } from '@shared/entity-context/components/entity-timeline-panel/entity-timeline-panel';

describe('EntityTimelinePanel', () => {
  let fixture: ComponentFixture<EntityTimelinePanel>;
  let service: { list: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      list: vi.fn().mockReturnValue(
        of({
          total: 1,
          items: [
            {
              id: 't1',
              eventType: 'ActivityCreated',
              title: 'Follow-up criado',
              description: 'Ligação registrada',
              occurredAt: '2026-05-12T10:00:00Z',
              actorName: 'Admin Local',
            },
          ],
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [EntityTimelinePanel],
      providers: [
        provideRouter([]),
        { provide: EntityTimelineService, useValue: service },
        { provide: AuthService, useValue: authStub({ capabilities: FULL_ACCESS }) },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EntityTimelinePanel);
    fixture.componentRef.setInput('context', { entityType: 'Lead', entityId: 'lead-1' });
    fixture.detectChanges();
  });

  it('should load timeline by entity context', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(service.list).toHaveBeenCalledWith(
      { entityType: 'Lead', entityId: 'lead-1' },
      expect.objectContaining({ page: 1, pageSize: 10 }),
    );
    expect(text).toContain('Follow-up criado');



    expect(text).toContain('Interação');


    expect(fixture.nativeElement.querySelector('.entity-timeline__group-label')).not.toBeNull();
  });

  it('should render API error state', () => {
    service.list.mockReturnValueOnce(throwError(() => new Error('api')));
    fixture.componentRef.setInput('context', { entityType: 'Company', entityId: 'company-1' });
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Não foi possível carregar a timeline.',
    );
  });


  it('oferece registrar atividade já apontando para o registro aberto', () => {
    const link = [...fixture.nativeElement.querySelectorAll('a')].find((a: HTMLAnchorElement) =>
      a.textContent?.includes('Registrar atividade'),
    ) as HTMLAnchorElement;

    expect(link.getAttribute('href')).toContain('/app/activities/new');
    expect(link.getAttribute('href')).toContain('leadId=lead-1');
  });



  it('oferece o recorte de registros ligados só onde ele muda o resultado', () => {
    expect(fixture.nativeElement.querySelector('.entity-timeline__rollup')).toBeNull();

    fixture.componentRef.setInput('context', { entityType: 'Company', entityId: 'company-1' });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.entity-timeline__rollup')).not.toBeNull();
  });

  it('filtra por tipo e período em qualquer entidade', () => {
    const instance = fixture.componentInstance as unknown as {
      filters: { patchValue(value: Record<string, unknown>): void };
      applyFilters(): void;
    };

    instance.filters.patchValue({ eventType: 'Meeting', from: '2026-05-01' });
    instance.applyFilters();

    expect(service.list).toHaveBeenLastCalledWith(
      { entityType: 'Lead', entityId: 'lead-1' },
      expect.objectContaining({ eventType: 'Meeting' }),
    );
  });
});
