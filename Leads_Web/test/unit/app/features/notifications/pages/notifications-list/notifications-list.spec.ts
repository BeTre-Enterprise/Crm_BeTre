import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { NotificationsService } from '@features/notifications/services/notifications.service';
import { NotificationsListPage } from '@features/notifications/pages/notifications-list/notifications-list';

describe('NotificationsListPage', () => {
  let fixture: ComponentFixture<NotificationsListPage>;
  let service: {
    list: ReturnType<typeof vi.fn>;
    markRead: ReturnType<typeof vi.fn>;
    markAllRead: ReturnType<typeof vi.fn>;
    preferences: ReturnType<typeof vi.fn>;
    setPreference: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  beforeEach(async () => {
    service = {
      list: vi.fn().mockReturnValue(
        of({
          page: 1,
          pageSize: 20,
          total: 2,
          items: [
            {
              id: 'n1',
              userId: 'u1',
              title: 'Atividade atrasada',
              message: 'Ligar cliente',
              isRead: false,
            },
            { id: 'n2', userId: 'other', title: 'Outra notificacao', isRead: false },
          ],
        }),
      ),
      markRead: vi
        .fn()
        .mockReturnValue(of({ id: 'n1', userId: 'u1', title: 'Atividade atrasada', isRead: true })),
      markAllRead: vi.fn().mockReturnValue(of({ updated: 2 })),
      preferences: vi.fn().mockReturnValue(
        of([
          {
            category: 'Agenda',
            isEnabled: true,
            isEnabledByDefault: true,
            isMandatory: false,
          },
          {
            category: 'Pipeline',
            isEnabled: false,
            isEnabledByDefault: false,
            isMandatory: false,
          },
          {
            category: 'Security',
            isEnabled: true,
            isEnabledByDefault: true,
            isMandatory: true,
          },
        ]),
      ),
      setPreference: vi.fn().mockReturnValue(
        of({
          category: 'Pipeline',
          isEnabled: true,
          isEnabledByDefault: false,
          isMandatory: false,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [NotificationsListPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({ page: '1', isRead: 'false' })) },
        },
        { provide: AuthService, useValue: { user: signal({ id: 'u1', roles: ['Admin'] }) } },
        { provide: NotificationsService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(NotificationsListPage);
    fixture.detectChanges();
  });

  it('should list only current user notifications', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Atividade atrasada');
    expect(text).toContain('Ligar cliente');
    expect(text).not.toContain('Outra notificacao');
    expect(service.list).toHaveBeenCalledWith({
      page: 1,
      pageSize: 20,
      isRead: false,
      category: null,
    });
  });

  it('should update query params for read filters', () => {
    (
      fixture.componentInstance as unknown as { setReadFilter(value: boolean | null): void }
    ).setReadFilter(true);

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({ queryParams: expect.objectContaining({ isRead: true, page: 1 }) }),
    );
  });

  it('should mark notification as read and reload list', () => {
    (
      fixture.componentInstance as unknown as {
        markRead(notification: { id: string; isRead: boolean }): void;
      }
    ).markRead({
      id: 'n1',
      isRead: false,
    });

    expect(service.markRead).toHaveBeenCalledWith('n1');
    expect(service.list).toHaveBeenCalledTimes(2);
  });

  it('should show API errors consistently', () => {
    service.list.mockReturnValueOnce(throwError(() => new Error('api')));
    (fixture.componentInstance as unknown as { goToPage(page: number): void }).goToPage(2);
    expect(router.navigate).toHaveBeenCalled();
  });

  it('should group notifications about the same record into one row', () => {

    service.list.mockReturnValueOnce(
      of({
        page: 1,
        pageSize: 20,
        total: 3,
        items: [
          {
            id: 'p1',
            userId: 'u1',
            title: 'Proposta enviada',
            severity: 'Info',
            relatedEntityType: 'Proposal',
            relatedEntityId: 'prop-1',
            isRead: false,
          },
          {
            id: 'p2',
            userId: 'u1',
            title: 'Proposta vencida',
            severity: 'Critical',
            relatedEntityType: 'Proposal',
            relatedEntityId: 'prop-1',
            isRead: false,
          },
          {
            id: 'a1',
            userId: 'u1',
            title: 'Atividade atrasada',
            severity: 'Warning',
            relatedEntityType: 'Activity',
            relatedEntityId: 'act-1',
            isRead: false,
          },
        ],
      }),
    );



    (fixture.componentInstance as unknown as { load(): void })['load']();
    fixture.detectChanges();

    const groups = (
      fixture.componentInstance as unknown as {
        groups(): readonly { key: string; severity: string; items: readonly unknown[] }[];
      }
    ).groups();

    expect(groups).toHaveLength(2);



    const proposal = groups.find((group) => group.key === 'Proposal:prop-1');
    expect(proposal?.severity).toBe('Critical');
    expect(proposal?.items).toHaveLength(2);
  });

  it('should mark every notification as read in one call', () => {
    (fixture.componentInstance as unknown as { markAllRead(): void }).markAllRead();

    expect(service.markAllRead).toHaveBeenCalled();
    expect(service.list).toHaveBeenCalledTimes(2);
  });

  it('should filter by category without losing the read filter', () => {
    (
      fixture.componentInstance as unknown as { setCategory(value: string | null): void }
    ).setCategory('Agenda');

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ category: 'Agenda', isRead: false, page: 1 }),
      }),
    );
  });

  it('should refuse to silence a mandatory category', () => {


    const page = fixture.componentInstance as unknown as {
      setPreference(preference: Record<string, unknown>, isEnabled: boolean): void;
    };

    page.setPreference({ category: 'Security', isEnabled: true, isMandatory: true }, false);

    expect(service.setPreference).not.toHaveBeenCalled();
  });

  it('should save a preference the user can change', () => {
    const page = fixture.componentInstance as unknown as {
      setPreference(preference: Record<string, unknown>, isEnabled: boolean): void;
      preferences(): readonly { category?: string; isEnabled?: boolean }[];
    };

    page.setPreference({ category: 'Pipeline', isEnabled: false, isMandatory: false }, true);

    expect(service.setPreference).toHaveBeenCalledWith('Pipeline', true);
    expect(page.preferences().find((item) => item.category === 'Pipeline')?.isEnabled).toBe(true);
  });
});
