import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { ActivitiesService } from '@features/activities/services/activities.service';
import { ActivityRefreshService } from '@features/activities/services/activity-refresh.service';
import { ActivitiesListPage } from '@features/activities/pages/activities-list/activities-list';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('ActivitiesListPage', () => {
  let fixture: ComponentFixture<ActivitiesListPage>;
  let service: {
    search: ReturnType<typeof vi.fn>;
    complete: ReturnType<typeof vi.fn>;
    start: ReturnType<typeof vi.fn>;
  };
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
              id: 'a1',
              subject: 'Follow-up',
              type: 'Call',
              status: 'Open',
              dueAt: '2026-05-11T15:00:00Z',
            },
          ],
        }),
      ),
      complete: vi.fn().mockReturnValue(of({ id: 'a1', status: 'Done' })),
      start: vi.fn().mockReturnValue(of({ id: 'a1', status: 'InProgress' })),
    };

    await TestBed.configureTestingModule({
      imports: [ActivitiesListPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({ status: 'Open', view: 'list' })) },
        },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: FULL_ACCESS }),
        },
        { provide: UsersLookupService, useValue: { getOwnerOptions: () => of([]) } },
        { provide: ActivitiesService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(ActivitiesListPage);
    fixture.detectChanges();
  });

  it('should render list and apply filters through query params', () => {
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Follow-up');

    fixture.componentInstance['filtersForm'].patchValue({ type: 'Call' });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ type: 'Call', status: 'Open' }),
      }),
    );
  });

  it('should ask for the outcome before completing an activity', () => {


    const page = fixture.componentInstance as unknown as {
      askToComplete(activity: { id: string; status: string }): void;
      completing(): { id: string } | null;
      confirmCompletion(decision: { reasonId: string; detail: string }): void;
    };

    page.askToComplete({ id: 'a1', status: 'Open' });

    expect(service.complete).not.toHaveBeenCalled();
    expect(page.completing()?.id).toBe('a1');

    page.confirmCompletion({ reasonId: 'Successful', detail: 'Fechado na ligacao.' });

    expect(service.complete).toHaveBeenCalledWith('a1', 'Successful', 'Fechado na ligacao.');
    expect(page.completing()).toBeNull();

    TestBed.inject(ActivityRefreshService).notify('completed');
    expect(service.search).toHaveBeenCalledTimes(2);
  });

  it('should ask the server for the scope instead of slicing the page', () => {


    const page = fixture.componentInstance as unknown as {
      setView(view: string): void;
      view: string;
    };

    for (const [view, scope] of [
      ['today', 'Today'],
      ['upcoming', 'Upcoming'],
      ['overdue', 'Overdue'],
    ] as const) {
      service.search.mockClear();
      page.view = view;
      (fixture.componentInstance as unknown as { load?: () => void })['load']?.();

      expect(service.search).toHaveBeenCalledWith(expect.objectContaining({ scope }));
      expect(service.search).not.toHaveBeenCalledWith(expect.objectContaining({ overdue: true }));
    }
  });

  it('should not send a date range on scoped views', () => {


    const page = fixture.componentInstance as unknown as { view: string; load?: () => void };
    service.search.mockClear();
    page.view = 'today';
    page['load']?.();

    const filters = service.search.mock.calls.at(-1)?.[0] as Record<string, unknown>;
    expect(filters['from']).toBeUndefined();
    expect(filters['to']).toBeUndefined();
    expect(filters['timeZone']).toBeTruthy();
  });

  it('should hide the week grid when the week has nothing in it', () => {

    const page = fixture.componentInstance as unknown as {
      view: string;
      showWeekGrid(): boolean;
      page: { set(value: unknown): void };
      loading: { set(value: boolean): void };
    };

    page.view = 'week';
    page.loading.set(false);
    page.page.set({ page: 1, pageSize: 20, total: 0, items: [] });

    expect(page.showWeekGrid()).toBe(false);

    page.page.set({
      page: 1,
      pageSize: 20,
      total: 1,
      items: [{ id: 'a1', subject: 'Reuniao', type: 'Meeting', status: 'Open' }],
    });

    expect(page.showWeekGrid()).toBe(true);
  });

  it('should read priority from the field and not from the due date', () => {


    const page = fixture.componentInstance as unknown as {
      priorityMark(activity: Record<string, unknown>): string;
      isPriorityVisible(activity: Record<string, unknown>): boolean;
    };

    expect(page.priorityMark({ status: 'Open', priority: 'Urgent' })).toBe('!!');
    expect(page.priorityMark({ status: 'Open', priority: 'High' })).toBe('!');
    expect(page.isPriorityVisible({ status: 'Open', priority: 'Normal' })).toBe(false);
  });

  it('should show the real status instead of replacing it with "atrasada"', () => {

    const page = fixture.componentInstance as unknown as {
      statusLabel(activity: Record<string, unknown>): string;
      isOverdue(activity: Record<string, unknown>): boolean;
    };

    const overdueInProgress = { status: 'InProgress', dueAt: '2020-01-01T10:00:00Z' };

    expect(page.statusLabel(overdueInProgress)).toBe('Em andamento');
    expect(page.isOverdue(overdueInProgress)).toBe(true);
    expect(page.statusLabel({ status: 'Cancelled' })).toBe('Cancelada');
  });

  it('should name the empty state after the view that is open', () => {
    const page = fixture.componentInstance as unknown as {
      view: string;
      emptyTitle(): string;
    };

    page.view = 'overdue';
    expect(page.emptyTitle()).toBe('Nenhuma atividade atrasada');

    page.view = 'today';
    expect(page.emptyTitle()).toBe('Nada vence hoje');
  });

  it('should start an open activity without closing it', () => {
    const page = fixture.componentInstance as unknown as {
      start(activity: { id: string; status: string }): void;
    };

    page.start({ id: 'a1', status: 'Open' });

    expect(service.start).toHaveBeenCalledWith('a1');
    expect(service.complete).not.toHaveBeenCalled();
  });
});
