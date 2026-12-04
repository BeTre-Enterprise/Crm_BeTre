import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { LeadWhatsAppPanel } from '@features/leads/components/lead-whatsapp-panel/lead-whatsapp-panel';
import {
  LeadWhatsAppService,
  type LeadWhatsAppStatus,
} from '@features/leads/services/lead-whatsapp.service';
import { authStub } from '@testing/auth-stub';

describe('LeadWhatsAppPanel', () => {
  let fixture: ComponentFixture<LeadWhatsAppPanel>;
  let service: { status: ReturnType<typeof vi.fn>; send: ReturnType<typeof vi.fn> };

  const baseStatus: LeadWhatsAppStatus = {
    available: true,
    botEnabled: true,
    phoneSuffix: '0000',
    windowOpen: true,
    windowEndsAt: '2026-12-05T12:00:00Z',
    optedOut: false,
    messages: [
      {
        id: 'm1',
        direction: 'in',
        text: 'Ainda tenho uma dúvida',
        at: '2026-12-04T12:00:00Z',
        failed: false,
      },
    ],
  };

  async function setup(status: Partial<LeadWhatsAppStatus> = {}, canWrite = true): Promise<void> {
    service = {
      status: vi.fn().mockReturnValue(of({ ...baseStatus, ...status })),
      send: vi
        .fn()
        .mockReturnValue(
          of({
            id: 'm2',
            direction: 'out',
            text: 'Oi!',
            at: '2026-12-04T13:00:00Z',
            failed: false,
          }),
        ),
    };

    await TestBed.configureTestingModule({
      imports: [LeadWhatsAppPanel],
      providers: [
        { provide: LeadWhatsAppService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: canWrite ? ['leads.read', 'leads.write'] : ['leads.read'],
          }),
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(LeadWhatsAppPanel);
    fixture.componentRef.setInput('leadId', 'lead-1');
    fixture.detectChanges();
  }

  const text = (): string => (fixture.nativeElement as HTMLElement).textContent ?? '';
  const panel = () =>
    fixture.componentInstance as unknown as {
      text: { setValue(value: string): void };
      send(): void;
    };

  afterEach(() => TestBed.resetTestingModule());

  it('shows the conversation and sends a reply inside the 24 h window', async () => {
    await setup();

    expect(text()).toContain('Ainda tenho uma dúvida');
    expect(text()).toContain('Final 0000');

    panel().text.setValue('  Oi!  ');
    panel().send();

    expect(service.send).toHaveBeenCalledWith('lead-1', 'Oi!');
  });

  it('renders nothing for leads that did not come from WhatsApp', async () => {
    await setup({ available: false, messages: [] });

    expect(text().trim()).toBe('');
  });

  it('explains the closed window instead of offering the composer', async () => {
    await setup({ windowOpen: false });

    expect(text()).toContain('Passaram 24 horas');
    expect(text()).not.toContain('Responder pelo WhatsApp');
  });

  it('respects the client opt-out', async () => {
    await setup({ optedOut: true });

    expect(text()).toContain('pediu para não receber');
    panel().send();
    expect(service.send).not.toHaveBeenCalled();
  });

  it('keeps the composer away from read-only users', async () => {
    await setup({}, false);

    expect(text()).toContain('não faz parte do seu acesso');
    expect(text()).not.toContain('Enviar');
  });

  it('shows the API reason when Meta refuses the message', async () => {
    await setup();
    service.send.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 502,
            error: { message: 'A Meta recusou o acesso (token vencido ou sem permissão).' },
          }),
      ),
    );

    panel().text.setValue('Oi');
    panel().send();
    fixture.detectChanges();

    expect(text()).toContain('token vencido');
  });
});
