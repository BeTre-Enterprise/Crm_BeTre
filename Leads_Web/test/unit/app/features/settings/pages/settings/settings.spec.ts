import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { ApiApiService } from '@core/api/generated/services/api-api.service';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { SettingsPage } from '@features/settings/pages/settings/settings';

describe('SettingsPage', () => {
  let fixture: ComponentFixture<SettingsPage>;
  let requestEmailChange: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    requestEmailChange = vi.fn().mockReturnValue(of(undefined));

    await TestBed.configureTestingModule({
      imports: [SettingsPage],
      providers: [
        provideRouter([]),
        { provide: ApiApiService, useValue: { requestEmailChange } },
        { provide: ToastService, useValue: { success: vi.fn(), warning: vi.fn(), error: vi.fn() } },
        {
          provide: AuthService,
          useValue: {
            user: signal({
              id: 'user-1',
              name: 'Admin Local',
              email: 'admin@betre.local',
              roles: ['Admin'],
            }),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SettingsPage);
    fixture.detectChanges();
  });

  it('should expose personal preferences and account security', () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Localização e datas');
    expect(compiled.textContent).toContain('Solicitar alteração de e-mail');
    expect(compiled.querySelector('#time-zone')).not.toBeNull();
  });

  it('should not duplicate account and administration actions', () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).not.toContain('Sair da conta');
    expect(compiled.textContent).not.toContain('Usuários e papéis');
    expect(compiled.textContent).not.toContain('LGPD');
  });

  it('sends the generated email-change contract', () => {


    const component = fixture.componentInstance as unknown as {
      requestedEmail: string;
      emailChangeReason: string;
      requestEmailChange(): void;
    };
    component.requestedEmail = 'novo@betre.com.br';
    component.emailChangeReason = 'Atualização cadastral';
    component.requestEmailChange();

    expect(requestEmailChange).toHaveBeenCalledWith({
      body: { requestedEmail: 'novo@betre.com.br', reason: 'Atualização cadastral' },
    });
  });
});
