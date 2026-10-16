import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { vi } from 'vitest';

import type { Capability } from '@core/api/generated/models/capability';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { authStub } from '@testing/auth-stub';

import { RateCardService } from '@features/rate-card/services/rate-card.service';
import { RateCardDetailPage } from '@features/rate-card/pages/rate-card-detail/rate-card-detail';

describe('RateCardDetailPage', () => {
  let service: {
    getRate: ReturnType<typeof vi.fn>;
    deleteRate: ReturnType<typeof vi.fn>;
    closeRate: ReturnType<typeof vi.fn>;
  };
  let toasts: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };

  const day = 24 * 60 * 60 * 1000;

  function rate(overrides: Record<string, unknown> = {}) {
    return {
      id: 'rate-1',
      laborRoleId: 'role-1',
      laborRoleName: 'Dev .NET Pleno',
      hourlyRate: 180,
      currency: 'BRL',
      validFrom: new Date(Date.now() - 30 * day).toISOString(),
      validTo: null,
      notes: null,
      createdAt: '2026-01-01T00:00:00Z',
      ...overrides,
    };
  }

  async function setup(
    current = rate(),
    capabilities: readonly Capability[] = ['catalog.read', 'catalog.write', 'catalog.delete'],
  ): Promise<ComponentFixture<RateCardDetailPage>> {
    TestBed.resetTestingModule();
    service = {
      getRate: vi.fn().mockReturnValue(of(current)),
      deleteRate: vi.fn().mockReturnValue(of(void 0)),
      closeRate: vi.fn().mockReturnValue(of({ ...current, validTo: new Date().toISOString() })),
    };
    toasts = { success: vi.fn(), error: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [RateCardDetailPage],
      providers: [
        provideRouter([]),
        { provide: RateCardService, useValue: service },
        { provide: AuthService, useValue: authStub({ capabilities: [...capabilities] }) },
        { provide: ToastService, useValue: toasts },
        {
          provide: ActivatedRoute,
          useValue: {
            paramMap: new BehaviorSubject(convertToParamMap({ id: 'rate-1' })).asObservable(),
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(RateCardDetailPage);
    fixture.detectChanges();
    return fixture;
  }

  it('offers closing, not deleting, for a rate already in effect', async () => {


    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('Encerrar vigência');
    expect(fixture.nativeElement.textContent).not.toContain('Excluir');
  });

  it('offers editing and deleting for a scheduled adjustment', async () => {
    const fixture = await setup(rate({ validFrom: new Date(Date.now() + 30 * day).toISOString() }));

    expect(fixture.nativeElement.textContent).toContain('Excluir');
    expect(fixture.nativeElement.textContent).toContain('Editar');
    expect(fixture.nativeElement.textContent).not.toContain('Encerrar vigência');
  });

  it('offers neither for a closed period', async () => {
    const fixture = await setup(
      rate({
        validFrom: new Date(Date.now() - 90 * day).toISOString(),
        validTo: new Date(Date.now() - 30 * day).toISOString(),
      }),
    );

    expect(fixture.nativeElement.textContent).not.toContain('Excluir');
    expect(fixture.nativeElement.textContent).not.toContain('Encerrar vigência');
    expect(fixture.nativeElement.textContent).toContain('Período encerrado');
  });

  it('describes the period instead of calling everything current', async () => {
    const closed = await setup(
      rate({
        validFrom: new Date(Date.now() - 90 * day).toISOString(),
        validTo: new Date(Date.now() - 30 * day).toISOString(),
      }),
    );
    expect(closed.nativeElement.textContent).not.toContain('Valor vigente');

    const scheduled = await setup(
      rate({ validFrom: new Date(Date.now() + 10 * day).toISOString() }),
    );
    expect(scheduled.nativeElement.textContent).toContain('Reajuste agendado');
  });

  it('closes with no date, meaning "stops now"', async () => {
    const fixture = await setup();
    fixture.componentInstance['closeValidity']();

    expect(service.closeRate).toHaveBeenCalledWith('rate-1', { validTo: null });
  });

  it('repeats the API refusal instead of a generic message', async () => {
    const fixture = await setup();
    service.closeRate.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { message: 'Nao e possivel encerrar uma vigencia no passado.' },
          }),
      ),
    );

    fixture.componentInstance['closeValidity']();

    expect(toasts.error).toHaveBeenCalledWith(
      'Não foi possível encerrar',
      'Nao e possivel encerrar uma vigencia no passado.',
    );
  });

  it('tells how to reprice instead of letting the user edit the value', async () => {
    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('encerre esta vigência');
    expect(fixture.nativeElement.textContent).not.toContain('Editar');
  });
});
