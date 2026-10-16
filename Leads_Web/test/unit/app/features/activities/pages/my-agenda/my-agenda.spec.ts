import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { ActivitiesService } from '@features/activities/services/activities.service';
import { ActivityRefreshService } from '@features/activities/services/activity-refresh.service';
import { MyAgendaPage } from '@features/activities/pages/my-agenda/my-agenda';
import { authStub } from '@testing/auth-stub';

describe('MyAgendaPage', () => {
  let fixture: ComponentFixture<MyAgendaPage>;
  let service: { agenda: ReturnType<typeof vi.fn>; complete: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(async () => {
    service = {
      agenda: vi.fn().mockReturnValue(
        of({
          filter: 'All',
          total: 3,
          items: [
            { id: 'a1', subject: 'Ligar cliente', status: 'Open', type: 'Call', isOverdue: true },
            {
              id: 'a2',
              subject: 'Enviar proposta',
              status: 'Open',
              type: 'Email',
              isDueToday: true,
            },
            { id: 'a3', subject: 'Ata enviada', status: 'Done', type: 'Task' },
          ],
        }),
      ),
      complete: vi.fn().mockReturnValue(of({ id: 'a1', status: 'Done' })),
    };

    await TestBed.configureTestingModule({
      imports: [MyAgendaPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({ filter: 'All' })) },
        },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: ['activities.read', 'activities.write', 'activities.complete'],
            user: { id: 'owner-1' },
          }),
        },
        { provide: ActivitiesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(MyAgendaPage);
    fixture.detectChanges();
  });

  it('should render agenda filters and grouped priorities', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Atrasadas');
    expect(text).toContain('Hoje');
    expect(text).toContain('Ligar cliente');
    expect(text).toContain('Enviar proposta');
    expect(service.agenda).toHaveBeenCalledWith(
      expect.objectContaining({ filter: 'All', page: 1, pageSize: 20 }),
    );
  });

  it('should update query params when filter changes', () => {
    (fixture.componentInstance as unknown as { setFilter(filter: string): void }).setFilter(
      'Overdue',
    );

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ filter: 'Overdue', page: 1 }),
      }),
    );
  });

  it('should record the outcome when completing from the agenda', () => {
    const page = fixture.componentInstance as unknown as {
      askToComplete(activity: { id: string }): void;
      confirmCompletion(decision: { reasonId: string; detail: string }): void;
    };

    page.askToComplete({ id: 'a1' });
    page.confirmCompletion({ reasonId: 'Rescheduled', detail: 'Cliente pediu na sexta.' });
    TestBed.inject(ActivityRefreshService).notify('completed');

    expect(service.complete).toHaveBeenCalledWith('a1', 'Rescheduled', 'Cliente pediu na sexta.');
    expect(service.agenda).toHaveBeenCalledTimes(2);
  });
});
