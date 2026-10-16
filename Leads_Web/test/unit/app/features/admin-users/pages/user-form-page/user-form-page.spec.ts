import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { ToastService } from '@core/services/toast.service';

import { AdminUsersService } from '@features/admin-users/services/admin-users.service';
import { UserFormPage } from '@features/admin-users/pages/user-form-page/user-form-page';

describe('UserFormPage', () => {
  it('invites a user, with no credential in the payload', async () => {
    const create = vi.fn().mockReturnValue(
      of({
        id: 'user-1',
        name: 'Admin',
        email: 'admin@betre.local',
        roles: ['Admin'],
        isActive: true,
        createdAt: '2026-05-01T00:00:00Z',
      }),
    );
    const navigate = vi.fn();

    await TestBed.configureTestingModule({
      imports: [UserFormPage],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        { provide: AdminUsersService, useValue: { create, update: vi.fn(), getById: vi.fn() } },
        { provide: ToastService, useValue: { success: vi.fn() } },
        { provide: Router, useValue: { navigate } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({}) } } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(UserFormPage);
    fixture.detectChanges();
    (fixture.componentInstance as unknown as { save: (payload: unknown) => void }).save({
      name: 'Admin',
      email: 'admin@betre.local',
      roles: ['Admin'],
    });


    expect(create).toHaveBeenCalledWith({
      name: 'Admin',
      email: 'admin@betre.local',
      roles: ['Admin'],
    });
    expect(navigate).toHaveBeenCalledWith(['/app/users', 'user-1']);
  });

  it('updates a user without a critical role change, straight through', async () => {
    const update = vi.fn().mockReturnValue(
      of({
        id: 'user-1',
        name: 'Admin',
        email: 'admin@betre.local',
        roles: ['Admin'],
        isActive: true,
        createdAt: '2026-05-01T00:00:00Z',
      }),
    );

    await TestBed.configureTestingModule({
      imports: [UserFormPage],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        {
          provide: AdminUsersService,
          useValue: { create: vi.fn(), update, getById: vi.fn().mockReturnValue(of(null)) },
        },
        { provide: ToastService, useValue: { success: vi.fn() } },
        { provide: Router, useValue: { navigate: vi.fn() } },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'user-1' }) } },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(UserFormPage);
    fixture.detectChanges();
    (fixture.componentInstance as unknown as { save: (payload: unknown) => void }).save({
      name: 'Admin',
      email: 'admin@betre.local',
      roles: ['Admin'],
    });

    expect(update).toHaveBeenCalledWith('user-1', {
      name: 'Admin',
      email: 'admin@betre.local',
      roles: ['Admin'],
    });
  });

  it('holds a role change that grants Admin until it is confirmed', async () => {



    const { fixture, update } = await editing(['Comercial']);
    const component = fixture.componentInstance as unknown as {
      save: (payload: unknown) => void;
      confirmCriticalChange: () => void;
      criticalChangeMessage: () => string;
    };

    component.save({ name: 'Admin', email: 'admin@betre.local', roles: ['Admin'] });

    expect(update).not.toHaveBeenCalled();
    expect(component.criticalChangeMessage()).toContain('passa a administrar o CRM');

    component.confirmCriticalChange();

    expect(update).toHaveBeenCalledWith('user-1', {
      name: 'Admin',
      email: 'admin@betre.local',
      roles: ['Admin'],
    });
  });

  it('holds a role change that revokes Admin, and warns about the last admin', async () => {
    const { fixture, update } = await editing(['Admin']);
    const component = fixture.componentInstance as unknown as {
      save: (payload: unknown) => void;
      criticalChangeMessage: () => string;
    };

    component.save({ name: 'Admin', email: 'admin@betre.local', roles: ['Leitura'] });

    expect(update).not.toHaveBeenCalled();
    expect(component.criticalChangeMessage()).toContain('deixa de administrar o CRM');
    expect(component.criticalChangeMessage()).toContain('último admin ativo');
  });

  it('does not stop a role change that stays inside the commercial operation', async () => {

    const { fixture, update } = await editing(['Comercial']);
    const component = fixture.componentInstance as unknown as { save: (payload: unknown) => void };

    component.save({ name: 'Admin', email: 'admin@betre.local', roles: ['Leitura'] });

    expect(update).toHaveBeenCalled();
  });
});

async function editing(roles: string[]) {
  TestBed.resetTestingModule();

  const current = {
    id: 'user-1',
    name: 'Admin',
    email: 'admin@betre.local',
    roles,
    isActive: true,
    createdAt: '2026-05-01T00:00:00Z',
  };
  const update = vi.fn().mockReturnValue(of(current));

  await TestBed.configureTestingModule({
    imports: [UserFormPage],
    providers: [
      provideHttpClient(),
      provideRouter([]),
      {
        provide: AdminUsersService,
        useValue: { create: vi.fn(), update, getById: vi.fn().mockReturnValue(of(current)) },
      },
      { provide: ToastService, useValue: { success: vi.fn() } },
      { provide: Router, useValue: { navigate: vi.fn() } },
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { paramMap: convertToParamMap({ id: 'user-1' }) } },
      },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(UserFormPage);
  fixture.detectChanges();

  return { fixture, update };
}
