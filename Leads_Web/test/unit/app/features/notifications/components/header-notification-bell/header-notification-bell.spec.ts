import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { NotificationsService } from '@features/notifications/services/notifications.service';
import { HeaderNotificationBell } from '@features/notifications/components/header-notification-bell/header-notification-bell';

describe('HeaderNotificationBell', () => {
  let fixture: ComponentFixture<HeaderNotificationBell>;
  let service: {
    refreshed$: Subject<void>;
    list: ReturnType<typeof vi.fn>;
    unreadCount: ReturnType<typeof vi.fn>;
    markRead: ReturnType<typeof vi.fn>;
    markAllRead: ReturnType<typeof vi.fn>;
  };
  let toast: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      refreshed$: new Subject<void>(),
      list: vi.fn().mockReturnValue(
        of({
          total: 2,
          items: [
            {
              id: 'n1',
              userId: 'u1',
              title: 'Follow-up vencido',
              message: 'A atividade passou do prazo.',
              type: 'ActivityOverdue',
              relatedEntityType: 'Activity',
              relatedEntityId: 'a1',
              createdAt: '2026-05-12T10:00:00Z',
              isRead: false,
            },
            { id: 'n2', userId: 'other', title: 'Outra sessao', isRead: false },
          ],
        }),
      ),
      unreadCount: vi.fn().mockReturnValue(of({ total: 1, items: [] })),
      markRead: vi
        .fn()
        .mockReturnValue(of({ id: 'n1', userId: 'u1', title: 'Follow-up vencido', isRead: true })),
      markAllRead: vi.fn().mockReturnValue(of({ updated: 2 })),
    };
    toast = { success: vi.fn(), error: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [HeaderNotificationBell],
      providers: [
        provideRouter([]),
        { provide: NotificationsService, useValue: service },
        { provide: AuthService, useValue: { user: signal({ id: 'u1', roles: ['Comercial'] }) } },
        { provide: ToastService, useValue: toast },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(HeaderNotificationBell);
    fixture.detectChanges();
  });

  it('should render unread count and only current user notifications', () => {
    (fixture.componentInstance as unknown as { toggle(): void }).toggle();
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('1');
    expect(text).toContain('Follow-up vencido');
    expect(text).not.toContain('Outra sessao');
  });

  it('should mark a notification as read and refresh state', () => {
    (
      fixture.componentInstance as unknown as {
        markRead(notification: { id: string; isRead: boolean }): void;
      }
    ).markRead({
      id: 'n1',
      isRead: false,
    });

    expect(service.markRead).toHaveBeenCalledWith('n1');
    expect(toast.success).toHaveBeenCalled();
    expect(service.list).toHaveBeenCalledTimes(2);
  });

  it('should show feedback when mark-read fails', () => {
    service.markRead.mockReturnValueOnce(throwError(() => new Error('fail')));

    (
      fixture.componentInstance as unknown as {
        markRead(notification: { id: string; isRead: boolean }): void;
      }
    ).markRead({
      id: 'n1',
      isRead: false,
    });

    expect(toast.error).toHaveBeenCalled();
  });

  it('should preview only what still asks for something', () => {


    expect(service.list).toHaveBeenCalledWith(
      expect.objectContaining({ isRead: false, pageSize: 6 }),
    );
  });

  it('should badge the server total and not the page size', () => {

    expect(service.unreadCount).toHaveBeenCalled();

    const badge = (fixture.nativeElement as HTMLElement).querySelector('.notification-bell__count');
    expect(badge?.textContent?.trim()).toBe('1');
  });

  it('should mark every notification as read from the popover', () => {
    (fixture.componentInstance as unknown as { markAllRead(): void }).markAllRead();

    expect(service.markAllRead).toHaveBeenCalled();
    expect(toast.success).toHaveBeenCalled();
  });

  it('should not call mark-all when there is nothing unread', () => {
    service.unreadCount.mockReturnValue(of({ total: 0, items: [] }));
    (fixture.componentInstance as unknown as { refresh(): void }).refresh();
    (fixture.componentInstance as unknown as { markAllRead(): void }).markAllRead();

    expect(service.markAllRead).not.toHaveBeenCalled();
  });

  it('should group notifications about the same record', () => {
    const groups = (
      fixture.componentInstance as unknown as {
        groups(): readonly { items: readonly unknown[] }[];
      }
    ).groups();


    expect(groups).toHaveLength(1);
    expect(groups[0]?.items).toHaveLength(1);
  });
});
