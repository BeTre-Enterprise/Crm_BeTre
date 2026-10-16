import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import type { Capability } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

import { AdminUsersService } from '@features/admin-users/services/admin-users.service';
import { UserDetailPage } from '@features/admin-users/pages/user-detail/user-detail';

describe('UserDetailPage', () => {
  let service: {
    getById: ReturnType<typeof vi.fn>;
    activate: ReturnType<typeof vi.fn>;
    deactivate: ReturnType<typeof vi.fn>;
    resetPassword: ReturnType<typeof vi.fn>;
    delete: ReturnType<typeof vi.fn>;
    getAccess: ReturnType<typeof vi.fn>;
    getAccessHistory: ReturnType<typeof vi.fn>;
  };

  async function setup(options?: {
    roles?: string[];
    targetId?: string;
    currentUserId?: string;
    capabilities?: readonly Capability[];
    history?: readonly {
      id: string;
      occurredAt: string;
      actorEmail: string | null;
      summary: string;
      tone: 'info' | 'success' | 'warning' | 'danger';
    }[];
  }): Promise<ComponentFixture<UserDetailPage>> {
    TestBed.resetTestingModule();
    const user = {
      id: options?.targetId ?? 'user-1',
      name: 'Admin Local',
      email: 'admin@betre.local',
      roles: options?.roles ?? ['Admin'],
      isActive: true,
      createdAt: '2026-05-01T00:00:00Z',
    };
    service = {
      getById: vi.fn().mockReturnValue(of(user)),
      activate: vi.fn().mockReturnValue(of({ ...user, isActive: true })),
      deactivate: vi.fn().mockReturnValue(of({ ...user, isActive: false })),
      resetPassword: vi.fn().mockReturnValue(
        of({
          userId: user.id,
          email: user.email,
          expiresAt: '2026-05-06T12:00:00Z',
          revokedSessions: 2,
        }),
      ),




      delete: vi.fn().mockReturnValue(of(null)),
      getAccess: vi.fn().mockReturnValue(
        of({
          user,
          capabilities: { 'leads.read': 'all', 'opportunities.delete': 'mine' },
        }),
      ),
      getAccessHistory: vi.fn().mockReturnValue(of(options?.history ?? [])),
    };

    await TestBed.configureTestingModule({
      imports: [UserDetailPage],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        { provide: AdminUsersService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: options?.capabilities ?? FULL_ACCESS,
            user: {
              id: options?.currentUserId ?? 'current-user',
              name: 'Current User',
              email: 'current@example.com',
              roles: ['Admin'],
              isActive: true,
            },
          }),
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'user-1' }) } },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(UserDetailPage);
    fixture.detectChanges();
    return fixture;
  }

  it('renders detail and roles', async () => {
    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('Admin Local');
    expect(fixture.nativeElement.textContent).toContain('admin@betre.local');
  });

  it('deactivates and asks for a reset link, without ever carrying a password', async () => {
    await setup();

    TestBed.runInInjectionContext(() => {
      const component = TestBed.createComponent(UserDetailPage).componentInstance as unknown as {
        deactivate: () => void;
        resetPassword: () => void;
      };
      component.deactivate();
      component.resetPassword();
    });

    expect(service.deactivate).toHaveBeenCalledWith('user-1');

    expect(service.resetPassword).toHaveBeenCalledWith('user-1');
  });

  it('hides delete for the current user and for Admin targets, and says why', async () => {


    const selfFixture = await setup({ roles: ['Comercial'], currentUserId: 'user-1' });
    expect(buttonText(selfFixture)).not.toContain('Excluir');
    expect(selfFixture.nativeElement.textContent).toContain('a própria conta');

    const adminFixture = await setup({ roles: ['Admin'], currentUserId: 'another-user' });
    expect(buttonText(adminFixture)).not.toContain('Excluir');
    expect(adminFixture.nativeElement.textContent).toContain('Remova o papel Admin antes');
  });

  it('offers only the actions the session can perform', async () => {
    const readOnly = await setup({
      roles: ['Comercial'],
      currentUserId: 'current-user',
      capabilities: ['users.read'],
    });

    const buttons = buttonText(readOnly);
    expect(buttons).not.toContain('Desativar');
    expect(buttons).not.toContain('Reemitir acesso');
    expect(buttons).not.toContain('Excluir');
    expect(readOnly.nativeElement.textContent).toContain('não faz parte do seu acesso');
  });

  it('shows the effective capabilities, named for a human', async () => {
    const fixture = await setup();
    const text = fixture.nativeElement.textContent as string;


    expect(text).toContain('Ver leads');
    expect(text).toContain('Excluir oportunidades');
    expect(text).toContain('somente os próprios registros');
  });

  it('reads the access history as sentences, never as an audit dump', async () => {
    const fixture = await setup({
      history: [
        {
          id: 'event-1',
          occurredAt: '2026-05-02T10:00:00Z',
          actorEmail: 'gestor@betre.local',
          summary: 'Papéis alterados de Comercial para Admin.',
          tone: 'danger',
        },
      ],
    });

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Papéis alterados de Comercial para Admin.');
    expect(text).toContain('gestor@betre.local');

    expect(text).not.toContain('oldValuesJson');
    expect(text).not.toContain('traceId');
  });

  it('says the history is unavailable instead of showing an empty panel', async () => {
    const fixture = await setup({ capabilities: ['users.read', 'users.write'] });

    expect(fixture.nativeElement.textContent).toContain(
      'Consultar a auditoria não faz parte do seu acesso',
    );
    expect(service.getAccessHistory).not.toHaveBeenCalled();
  });

  it('shows delete for a non-Admin target and navigates after success', async () => {
    const fixture = await setup({ roles: ['Comercial'], currentUserId: 'current-user' });
    expect(buttonText(fixture)).toContain('Excluir');

    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const component = fixture.componentInstance as unknown as { deleteUser: () => void };
    component.deleteUser();

    expect(service.delete).toHaveBeenCalledWith('user-1');
    expect(navigate).toHaveBeenCalledWith(['/app/users']);
  });

  it('keeps the page and explains when the delete is refused', async () => {


    const fixture = await setup({ roles: ['Comercial'], currentUserId: 'current-user' });
    service.delete.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));

    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const component = fixture.componentInstance as unknown as { deleteUser: () => void };
    component.deleteUser();
    fixture.detectChanges();

    expect(navigate).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Erro interno ao processar a solicitação.');
  });
});

function buttonText(fixture: ComponentFixture<UserDetailPage>): string[] {
  return Array.from(fixture.nativeElement.querySelectorAll('button')).map(
    (button) => (button as HTMLButtonElement).textContent?.trim() ?? '',
  );
}
