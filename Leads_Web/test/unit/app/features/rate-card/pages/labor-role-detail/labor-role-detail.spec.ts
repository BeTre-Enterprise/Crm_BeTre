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
import { LaborRoleDetailPage } from '@features/rate-card/pages/labor-role-detail/labor-role-detail';

describe('LaborRoleDetailPage', () => {
  let service: {
    getLaborRole: ReturnType<typeof vi.fn>;
    deactivateLaborRole: ReturnType<typeof vi.fn>;
    activateLaborRole: ReturnType<typeof vi.fn>;
    deleteLaborRole: ReturnType<typeof vi.fn>;
  };
  let toasts: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };

  function role(overrides: Record<string, unknown> = {}) {
    return {
      id: 'role-1',
      name: 'Dev .NET Pleno',
      level: 'Pleno',
      description: 'Entrega backend',
      isActive: true,
      createdAt: '2026-01-01T00:00:00Z',
      ...overrides,
    };
  }

  async function setup(
    capabilities: readonly Capability[] = ['catalog.read', 'catalog.write', 'catalog.delete'],
    active = true,
  ): Promise<ComponentFixture<LaborRoleDetailPage>> {
    TestBed.resetTestingModule();
    service = {
      getLaborRole: vi.fn().mockReturnValue(of(role({ isActive: active }))),
      deactivateLaborRole: vi.fn().mockReturnValue(of(role({ isActive: false }))),
      activateLaborRole: vi.fn().mockReturnValue(of(role({ isActive: true }))),
      deleteLaborRole: vi.fn().mockReturnValue(of(void 0)),
    };
    toasts = { success: vi.fn(), error: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [LaborRoleDetailPage],
      providers: [





        provideRouter([{ path: '**', children: [] }]),
        { provide: RateCardService, useValue: service },
        { provide: AuthService, useValue: authStub({ capabilities: [...capabilities] }) },
        { provide: ToastService, useValue: toasts },
        {
          provide: ActivatedRoute,
          useValue: {
            paramMap: new BehaviorSubject(convertToParamMap({ id: 'role-1' })).asObservable(),
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(LaborRoleDetailPage);
    fixture.detectChanges();
    return fixture;
  }

  it('offers the way back for an inactive role', async () => {


    const fixture = await setup(['catalog.read', 'catalog.write'], false);

    expect(fixture.nativeElement.textContent).toContain('Reativar');
    expect(fixture.nativeElement.textContent).not.toContain('Inativar');

    fixture.componentInstance['activate']();
    expect(service.activateLaborRole).toHaveBeenCalledWith('role-1');
  });

  it('does not present deactivate as a destructive action', async () => {


    const fixture = await setup();

    const buttons = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ) as HTMLButtonElement[];
    const deactivate = buttons.find((button) => button.textContent?.trim() === 'Inativar');
    const remove = buttons.find((button) => button.textContent?.trim() === 'Excluir');

    expect(deactivate?.className).not.toContain('ui-button--danger');
    expect(remove?.className).toContain('ui-button--danger');
  });

  it('sends the reason when deleting', async () => {
    const fixture = await setup();
    fixture.componentInstance['remove']('Cadastrado por engano');

    expect(service.deleteLaborRole).toHaveBeenCalledWith('role-1', 'Cadastrado por engano');
  });

  it('repeats the API conflict instead of a generic refusal', async () => {
    const fixture = await setup();
    service.deleteLaborRole.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: {
              message: 'Este cadastro esta em uso (3 em linhas de estimativa).',
            },
          }),
      ),
    );

    fixture.componentInstance['remove']('Tentativa');

    expect(toasts.error).toHaveBeenCalledWith(
      'Não foi possível excluir',
      'Este cadastro esta em uso (3 em linhas de estimativa).',
    );
  });

  it('keeps delete out of reach without the capability', async () => {
    const fixture = await setup(['catalog.read', 'catalog.write']);

    expect(fixture.nativeElement.textContent).toContain('Inativar');
    expect(fixture.nativeElement.textContent).not.toContain('Excluir');
  });

  it('explains where the price lives', async () => {

    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('Tabela de preços');
  });
});
