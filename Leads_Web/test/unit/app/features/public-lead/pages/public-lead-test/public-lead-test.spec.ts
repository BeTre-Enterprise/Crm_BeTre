import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';

import { PublicLeadService } from '@features/public-lead/services/public-lead.service';

import { PublicLeadTestPage } from '@features/public-lead/pages/public-lead-test/public-lead-test';

describe('PublicLeadTestPage', () => {
  let service: { createLead: ReturnType<typeof vi.fn> };

  async function setup(): Promise<ComponentFixture<PublicLeadTestPage>> {
    service = {
      createLead: vi.fn().mockReturnValue(of({ id: 'lead-1', status: 'Created' })),
    };

    await TestBed.configureTestingModule({
      imports: [PublicLeadTestPage],
      providers: [{ provide: PublicLeadService, useValue: service }],
    }).compileComponents();

    const fixture = TestBed.createComponent(PublicLeadTestPage);
    fixture.detectChanges();
    return fixture;
  }

  function fillValidForm(component: PublicLeadTestPage): void {
    component['form'].patchValue({
      name: 'Maria Lead',
      email: 'maria@empresa.com',
      message: 'Tenho interesse em software sob medida.',
      captchaToken: 'captcha-token',
      consentAccepted: true,
    });
  }

  it('submits a valid public lead payload', async () => {
    const fixture = await setup();
    fillValidForm(fixture.componentInstance);

    fixture.componentInstance['submit']();

    expect(service.createLead).toHaveBeenCalledWith(
      expect.objectContaining({
        name: 'Maria Lead',
        email: 'maria@empresa.com',
        captchaToken: 'captcha-token',
        consentAccepted: true,
        page: expect.objectContaining({ path: '/public/lead-test' }),
      }),
    );
  });

  it('does not submit invalid form', async () => {
    const fixture = await setup();

    fixture.componentInstance['submit']();

    expect(service.createLead).not.toHaveBeenCalled();
    expect(fixture.componentInstance['errors']()).toContain(
      'Revise os campos obrigatorios antes de enviar.',
    );
  });

  it('maps 400 errors to form feedback', async () => {
    const fixture = await setup();
    fillValidForm(fixture.componentInstance);
    service.createLead.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: {
              message: 'Payload invalido.',
              errors: [{ field: 'Email', error: 'E-mail invalido.' }],
            },
          }),
      ),
    );

    fixture.componentInstance['submit']();

    expect(fixture.componentInstance['apiError']('email')).toBe('E-mail invalido.');
  });

  it('shows 415 feedback', async () => {
    const fixture = await setup();
    fillValidForm(fixture.componentInstance);
    service.createLead.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 415, error: {} })),
    );

    fixture.componentInstance['submit']();

    expect(fixture.componentInstance['errors']()[0]).toContain('Formato');
  });
});
