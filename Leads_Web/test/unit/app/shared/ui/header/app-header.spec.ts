import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { GlobalSearchService } from '@core/search/global-search.service';
import { ToastService } from '@core/services/toast.service';
import { NotificationsService } from '@features/notifications/services/notifications.service';

import { AppHeader } from '@shared/ui/header/app-header';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('AppHeader', () => {
  let fixture: ComponentFixture<AppHeader>;
  let auth: ReturnType<typeof authStub> & { logout: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    auth = {
      ...authStub({
        capabilities: FULL_ACCESS,
        user: { id: 'u1', name: 'Admin Local', email: 'admin@betre.local', roles: ['Admin'] },
      }),
      logout: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [AppHeader],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth },
        {
          provide: NotificationsService,
          useValue: {
            refreshed$: new Subject<void>(),
            list: vi.fn().mockReturnValue(of({ total: 0, items: [] })),
            unreadCount: vi.fn().mockReturnValue(of({ total: 0, items: [] })),
            markRead: vi.fn(),
          },
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: GlobalSearchService,
          useValue: {
            search: vi.fn().mockReturnValue(of({ items: [], skippedForPermission: [] })),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AppHeader);
    fixture.detectChanges();
  });

  it('should render user initials and notification bell', () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('AL');
    expect(compiled.textContent).toContain('Notificações');
  });



  it('opens the command palette from the search button', async () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.querySelector('[role="dialog"]')).toBeNull();

    (compiled.querySelector('.app-header__search') as HTMLButtonElement).click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(compiled.querySelector('[role="dialog"]')).not.toBeNull();
  });

  it('opens the palette with Ctrl+K, the shortcut the button advertises', async () => {
    const compiled = fixture.nativeElement as HTMLElement;

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'k', ctrlKey: true }));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(compiled.querySelector('[role="dialog"]')).not.toBeNull();
  });

  it('should open profile menu and logout from it', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const avatar = compiled.querySelector('.app-header__avatar') as HTMLButtonElement;

    avatar.click();
    fixture.detectChanges();
    const button = Array.from(compiled.querySelectorAll('button')).find(
      (item) => item.textContent?.trim() === 'Sair',
    ) as HTMLButtonElement;
    button.click();

    expect(auth.logout).toHaveBeenCalledOnce();
  });
});
